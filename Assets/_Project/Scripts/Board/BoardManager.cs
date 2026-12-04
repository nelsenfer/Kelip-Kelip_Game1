using System.Collections.Generic;
using UnityEngine;

namespace ArnoldsGambit
{
    public class BoardManager : MonoBehaviour
    {
        [Header("Board Dimensions")]
        public int columns = 6;
        public int rows = 6; // Rows 0-2: Player (Blue), Rows 3-5: Enemy (Red)
        public int stagingSlotCount = 6;
        public float tileSize = 1.2f;
        public float tileSpacing = 0.1f;
        public float stagingGapZ = 0.85f;

        [Header("Optional Prefabs (Auto-generates primitives if null)")]
        public GridTile tilePrefab;
        public UnitAgent unitPrefab;

        [Header("Tile Colors")]
        public Color playerTileLight = new Color(0.22f, 0.42f, 0.68f);
        public Color playerTileDark = new Color(0.18f, 0.35f, 0.58f);
        public Color enemyTileLight = new Color(0.68f, 0.25f, 0.25f);
        public Color enemyTileDark = new Color(0.56f, 0.20f, 0.20f);
        public Color stagingTileColor = new Color(0.38f, 0.28f, 0.20f);

        private GridTile[,] _boardTiles;
        private readonly List<GridTile> _stagingTiles = new List<GridTile>();
        private readonly List<GridTile> _allTiles = new List<GridTile>();

        private readonly List<UnitAgent> _playerUnits = new List<UnitAgent>();
        private readonly List<UnitAgent> _enemyUnits = new List<UnitAgent>();

        private Transform _boardRoot;
        private Transform _unitsRoot;

        public IReadOnlyList<GridTile> AllTiles => _allTiles;
        public IReadOnlyList<UnitAgent> PlayerUnits => _playerUnits;
        public IReadOnlyList<UnitAgent> EnemyUnits => _enemyUnits;

        public void BuildBoardIfNeeded()
        {
            if (_boardTiles != null && _allTiles.Count > 0) return;

            EnsureUnitsRoot();

            // Reuse tiles already generated in Edit Mode if present and matching dimensions
            Transform existingBoard = transform.Find("BoardTiles");
            if (existingBoard != null && TryBindExistingBoard(existingBoard))
            {
                _boardRoot = existingBoard;
                return;
            }

            RebuildBoardNow();
        }

        [ContextMenu("Rebuild Board (Visible in Edit Mode)")]
        public void RebuildBoardNow()
        {
            Transform existingBoard = transform.Find("BoardTiles");
            if (existingBoard != null)
            {
                if (Application.isPlaying) Destroy(existingBoard.gameObject);
                else DestroyImmediate(existingBoard.gameObject);
            }

            _allTiles.Clear();
            _stagingTiles.Clear();

            _boardRoot = new GameObject("BoardTiles").transform;
            _boardRoot.SetParent(transform, false);

            EnsureUnitsRoot();

            _boardTiles = new GridTile[columns, rows];
            float step = tileSize + tileSpacing;
            float offsetX = (columns - 1) * step * 0.5f;
            float offsetZ = (rows - 1) * step * 0.5f;

            // Create Grid (e.g. 6x6)
            for (int r = 0; r < rows; r++)
            {
                bool isEnemyRow = r >= rows / 2;
                TileZone zone = isEnemyRow ? TileZone.Enemy : TileZone.Player;

                for (int c = 0; c < columns; c++)
                {
                    Vector3 pos = new Vector3(c * step - offsetX, 0f, r * step - offsetZ);
                    bool isEven = (r + c) % 2 == 0;
                    Color color = isEnemyRow
                        ? (isEven ? enemyTileLight : enemyTileDark)
                        : (isEven ? playerTileLight : playerTileDark);

                    GridTile tile = CreateTile($"Tile_{c}_{r}", pos, c, r, zone, color);
                    _boardTiles[c, r] = tile;
                }
            }

            // Create Staging Slots below Row 0 (War Table Edge)
            float stagingOffsetX = (stagingSlotCount - 1) * step * 0.5f;
            float stagingZ = -offsetZ - step - stagingGapZ;

            for (int i = 0; i < stagingSlotCount; i++)
            {
                Vector3 pos = new Vector3(i * step - stagingOffsetX, 0f, stagingZ);
                GridTile slot = CreateTile($"Staging_{i}", pos, i, -1, TileZone.Staging, stagingTileColor);
                _stagingTiles.Add(slot);
            }
        }

        private void EnsureUnitsRoot()
        {
            if (_unitsRoot != null) return;
            Transform existing = transform.Find("ActiveUnits");
            if (existing != null)
            {
                _unitsRoot = existing;
            }
            else
            {
                _unitsRoot = new GameObject("ActiveUnits").transform;
                _unitsRoot.SetParent(transform, false);
            }
        }

        private bool TryBindExistingBoard(Transform boardRoot)
        {
            GridTile[] foundTiles = boardRoot.GetComponentsInChildren<GridTile>();
            if (foundTiles == null || foundTiles.Length == 0) return false;

            _boardTiles = new GridTile[columns, rows];
            _stagingTiles.Clear();
            _allTiles.Clear();

            int boardCount = 0;
            foreach (GridTile tile in foundTiles)
            {
                tile.occupant = null;
                tile.ResetVisual();
                _allTiles.Add(tile);

                if (tile.zone == TileZone.Staging)
                {
                    _stagingTiles.Add(tile);
                }
                else if (tile.col >= 0 && tile.col < columns && tile.row >= 0 && tile.row < rows)
                {
                    _boardTiles[tile.col, tile.row] = tile;
                    boardCount++;
                }
            }

            _stagingTiles.Sort((a, b) => a.col.CompareTo(b.col));
            return boardCount == columns * rows && _stagingTiles.Count >= stagingSlotCount;
        }

        private GridTile CreateTile(string tileName, Vector3 localPos, int c, int r, TileZone zone, Color color)
        {
            GridTile tile;
            if (tilePrefab != null)
            {
                tile = Instantiate(tilePrefab, _boardRoot);
                tile.transform.localPosition = localPos;
            }
            else
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.SetParent(_boardRoot, false);
                go.transform.localPosition = localPos;
                go.transform.localScale = new Vector3(tileSize, 0.16f, tileSize);
                tile = go.AddComponent<GridTile>();
            }

            tile.name = tileName;
            tile.Initialize(c, r, zone, color);
            _allTiles.Add(tile);
            return tile;
        }

        public void LoadLevel(LevelDataSO level)
        {
            BuildBoardIfNeeded();
            ClearUnits();

            if (level == null)
            {
                Debug.LogWarning("[BoardManager] LevelDataSO belum di-assign!");
                return;
            }

            // Spawn Enemy Units
            foreach (UnitPlacement placement in level.enemyUnits)
            {
                if (placement.unitStats == null) continue;
                int c = Mathf.Clamp(placement.col, 0, columns - 1);
                int r = Mathf.Clamp(placement.row, rows / 2, rows - 1);
                GridTile tile = _boardTiles[c, r];

                if (tile.occupant != null)
                {
                    Debug.LogWarning($"[BoardManager] Tile musuh ({c},{r}) bentrok! Lewati unit {placement.unitStats.unitName}.");
                    continue;
                }

                UnitAgent enemy = SpawnUnit(placement.unitStats, Team.Enemy, tile);
                _enemyUnits.Add(enemy);
            }

            // Spawn Player Units into Staging Slots
            for (int i = 0; i < level.playerUnits.Count && i < _stagingTiles.Count; i++)
            {
                UnitStatsSO stats = level.playerUnits[i];
                if (stats == null) continue;

                GridTile slot = _stagingTiles[i];
                UnitAgent playerUnit = SpawnUnit(stats, Team.Player, slot);
                _playerUnits.Add(playerUnit);
            }
        }

        private UnitAgent SpawnUnit(UnitStatsSO stats, Team team, GridTile startTile)
        {
            UnitAgent agent;
            if (unitPrefab != null)
            {
                agent = Instantiate(unitPrefab, _unitsRoot);
            }
            else
            {
                GameObject go = new GameObject($"{team}_{stats.unitName}");
                go.transform.SetParent(_unitsRoot, false);
                agent = go.AddComponent<UnitAgent>();
            }

            agent.Initialize(stats, team, startTile);
            return agent;
        }

        public void ClearUnits()
        {
            foreach (UnitAgent u in _playerUnits)
                if (u != null) Destroy(u.gameObject);
            foreach (UnitAgent u in _enemyUnits)
                if (u != null) Destroy(u.gameObject);

            _playerUnits.Clear();
            _enemyUnits.Clear();

            foreach (GridTile tile in _allTiles)
            {
                tile.occupant = null;
                tile.ResetVisual();
            }
        }

        public bool AreAllPlayerUnitsDeployed()
        {
            if (_playerUnits.Count == 0) return false;

            foreach (UnitAgent unit in _playerUnits)
            {
                if (unit == null || unit.CurrentTile == null) return false;
                if (unit.CurrentTile.zone != TileZone.Player) return false;
            }
            return true;
        }

        public int GetDeployedPlayerCount()
        {
            int count = 0;
            foreach (UnitAgent unit in _playerUnits)
            {
                if (unit != null && unit.CurrentTile != null && unit.CurrentTile.zone == TileZone.Player)
                    count++;
            }
            return count;
        }

        public void HighlightValidDropTiles(GridTile hoveredTile, bool isDragging)
        {
            foreach (GridTile tile in _allTiles)
            {
                if (!isDragging)
                {
                    tile.ResetVisual();
                    continue;
                }

                bool valid = tile.zone == TileZone.Player || tile.zone == TileZone.Staging;
                bool hovered = valid && tile == hoveredTile;
                tile.SetHighlight(valid, hovered);
            }
        }
    }
}
