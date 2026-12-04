using UnityEngine;
using UnityEngine.InputSystem;

namespace ArnoldsGambit
{
    public class DragDropController : MonoBehaviour
    {
        [Header("References")]
        public Camera mainCamera;
        public BoardManager boardManager;

        [Header("Drag Feel")]
        public float dragHeight = 0.65f;
        public float dragSmoothSpeed = 22f;

        private UnitAgent _draggedUnit;
        private GridTile _originTile;
        private GridTile _hoveredTile;
        private Plane _dragPlane;

        private void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            _dragPlane = new Plane(Vector3.up, new Vector3(0f, dragHeight, 0f));
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Setup)
            {
                CancelDragIfActive();
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null || mainCamera == null) return;

            Vector2 mousePos = mouse.position.ReadValue();
            Ray ray = mainCamera.ScreenPointToRay(mousePos);

            if (mouse.leftButton.wasPressedThisFrame)
            {
                TryBeginDrag(ray);
            }
            else if (mouse.leftButton.isPressed && _draggedUnit != null)
            {
                UpdateDrag(ray);
            }
            else if (mouse.leftButton.wasReleasedThisFrame && _draggedUnit != null)
            {
                EndDrag();
            }
        }

        private void TryBeginDrag(Ray ray)
        {
            RaycastHit[] hits = Physics.RaycastAll(ray, 100f);
            foreach (RaycastHit hit in hits)
            {
                UnitAgent unit = hit.collider.GetComponentInParent<UnitAgent>();
                if (unit != null && unit.Team == Team.Player && unit.IsAlive)
                {
                    _draggedUnit = unit;
                    _originTile = unit.CurrentTile;
                    _draggedUnit.SetColliderEnabled(false);
                    boardManager.HighlightValidDropTiles(null, true);
                    return;
                }
            }
        }

        private void UpdateDrag(Ray ray)
        {
            if (_dragPlane.Raycast(ray, out float enter))
            {
                Vector3 targetPoint = ray.GetPoint(enter);
                _draggedUnit.transform.position = Vector3.Lerp(
                    _draggedUnit.transform.position,
                    targetPoint,
                    Time.unscaledDeltaTime * dragSmoothSpeed
                );
            }

            _hoveredTile = RaycastValidTile(ray);
            boardManager.HighlightValidDropTiles(_hoveredTile, true);
        }

        private void EndDrag()
        {
            if (_hoveredTile != null && (_hoveredTile.zone == TileZone.Player || _hoveredTile.zone == TileZone.Staging))
            {
                PlaceOrSwap(_draggedUnit, _originTile, _hoveredTile);
            }
            else
            {
                // Return to origin tile
                _draggedUnit.SnapToTile(_originTile);
            }

            _draggedUnit.SetColliderEnabled(true);
            _draggedUnit = null;
            _originTile = null;
            _hoveredTile = null;

            boardManager.HighlightValidDropTiles(null, false);
            GameManager.Instance.NotifyDeploymentChanged();
        }

        private void PlaceOrSwap(UnitAgent movingUnit, GridTile fromTile, GridTile toTile)
        {
            if (fromTile == toTile)
            {
                movingUnit.SnapToTile(fromTile);
                return;
            }

            UnitAgent otherUnit = toTile.occupant;
            if (otherUnit != null && otherUnit != movingUnit)
            {
                // Swap both units cleanly
                otherUnit.SnapToTile(fromTile);
                movingUnit.SnapToTile(toTile);
            }
            else
            {
                if (fromTile != null) fromTile.occupant = null;
                movingUnit.SnapToTile(toTile);
            }
        }

        private GridTile RaycastValidTile(Ray ray)
        {
            RaycastHit[] hits = Physics.RaycastAll(ray, 100f);
            foreach (RaycastHit hit in hits)
            {
                GridTile tile = hit.collider.GetComponentInParent<GridTile>();
                if (tile != null && (tile.zone == TileZone.Player || tile.zone == TileZone.Staging))
                {
                    return tile;
                }
            }
            return null;
        }

        private void CancelDragIfActive()
        {
            if (_draggedUnit == null) return;
            _draggedUnit.SnapToTile(_originTile);
            _draggedUnit.SetColliderEnabled(true);
            _draggedUnit = null;
            _originTile = null;
            _hoveredTile = null;
            if (boardManager != null)
                boardManager.HighlightValidDropTiles(null, false);
        }
    }
}
