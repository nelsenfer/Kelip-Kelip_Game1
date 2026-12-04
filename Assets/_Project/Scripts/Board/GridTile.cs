using UnityEngine;

namespace ArnoldsGambit
{
    public enum TileZone
    {
        Player,
        Enemy,
        Staging
    }

    [ExecuteAlways]
    public class GridTile : MonoBehaviour
    {
        public int col;
        public int row;
        public TileZone zone;
        public UnitAgent occupant;

        [Header("Visuals")]
        [SerializeField] private Renderer tileRenderer;
        [SerializeField] private Color baseColor = Color.gray;

        private MaterialPropertyBlock _propBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Color HoverTint = new Color(0.95f, 0.9f, 0.35f, 1f);
        private static readonly Color ValidDragTint = new Color(0.35f, 0.72f, 1f, 1f);

        public Vector3 UnitSnapPosition => transform.position + Vector3.up * 0.1f;

        private void OnEnable()
        {
            ApplyColor(baseColor);
        }

        public void Initialize(int colIndex, int rowIndex, TileZone tileZone, Color color)
        {
            col = colIndex;
            row = rowIndex;
            zone = tileZone;
            baseColor = color;

            if (tileRenderer == null)
                tileRenderer = GetComponentInChildren<Renderer>();

            ApplyColor(baseColor);
        }

        public void SetHighlight(bool isValidTarget, bool isHovered)
        {
            if (isHovered)
            {
                ApplyColor(HoverTint);
            }
            else if (isValidTarget && zone == TileZone.Player)
            {
                ApplyColor(ValidDragTint);
            }
            else
            {
                ApplyColor(baseColor);
            }
        }

        public void ResetVisual()
        {
            ApplyColor(baseColor);
        }

        private void ApplyColor(Color color)
        {
            if (tileRenderer == null)
                tileRenderer = GetComponentInChildren<Renderer>();
            if (tileRenderer == null) return;

            if (_propBlock == null)
                _propBlock = new MaterialPropertyBlock();

            tileRenderer.GetPropertyBlock(_propBlock);
            _propBlock.SetColor(BaseColorId, color);
            _propBlock.SetColor(ColorId, color);
            tileRenderer.SetPropertyBlock(_propBlock);
        }
    }
}
