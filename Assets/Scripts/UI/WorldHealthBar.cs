using UnityEngine;

namespace NexusKnight.UI
{
    /// <summary>
    /// Lightweight 2D world-space health bar rendered directly above a Hero, Alien, or Boss.
    /// Creates its own background and fill sprites at runtime so no extra prefab setup is required.
    /// </summary>
    public class WorldHealthBar : MonoBehaviour
    {
        [SerializeField] private Vector3 offset = new Vector3(0f, 0.85f, 0f);
        [SerializeField] private Vector2 barSize = new Vector2(1.1f, 0.13f);
        [SerializeField] private Color fillColor = new Color(0.2f, 0.9f, 0.35f, 1f);
        [SerializeField] private Color backgroundColor = new Color(0.1f, 0.1f, 0.12f, 0.85f);

        private Transform _barRoot;
        private Transform _fillPivot;
        private SpriteRenderer _fillRenderer;
        private static Sprite _pixelSprite;

        private void Awake()
        {
            BuildBar();
        }

        public void Configure(Vector3 localOffset, Vector2 size, Color color)
        {
            offset = localOffset;
            barSize = size;
            fillColor = color;
            if (_barRoot != null)
                _barRoot.localPosition = offset;
            if (_fillRenderer != null)
                _fillRenderer.color = fillColor;
            ApplyScale(1f);
        }

        public void SetProgress(float current, float max)
        {
            if (_fillPivot == null) BuildBar();
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            ApplyScale(ratio);
        }

        private void LateUpdate()
        {
            // Keep health bar upright even if spacecraft tilts
            if (_barRoot != null)
                _barRoot.rotation = Quaternion.identity;
        }

        private void BuildBar()
        {
            if (_barRoot != null) return;
            EnsurePixelSprite();

            GameObject root = new GameObject("WorldHealthBar");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = offset;
            _barRoot = root.transform;

            // Background bar
            GameObject bg = new GameObject("BG");
            bg.transform.SetParent(_barRoot, false);
            bg.transform.localScale = new Vector3(barSize.x, barSize.y, 1f);
            SpriteRenderer bgSr = bg.AddComponent<SpriteRenderer>();
            bgSr.sprite = _pixelSprite;
            bgSr.color = backgroundColor;
            bgSr.sortingOrder = 19;

            // Left-aligned fill pivot
            GameObject pivot = new GameObject("FillPivot");
            pivot.transform.SetParent(_barRoot, false);
            pivot.transform.localPosition = new Vector3(-barSize.x * 0.5f, 0f, 0f);
            _fillPivot = pivot.transform;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(_fillPivot, false);
            fill.transform.localPosition = new Vector3(barSize.x * 0.5f, 0f, 0f);
            fill.transform.localScale = new Vector3(barSize.x, barSize.y * 0.72f, 1f);
            _fillRenderer = fill.AddComponent<SpriteRenderer>();
            _fillRenderer.sprite = _pixelSprite;
            _fillRenderer.color = fillColor;
            _fillRenderer.sortingOrder = 20;
        }

        private void ApplyScale(float ratio)
        {
            if (_fillPivot != null)
                _fillPivot.localScale = new Vector3(ratio, 1f, 1f);
        }

        private static void EnsurePixelSprite()
        {
            if (_pixelSprite != null) return;
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _pixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }
    }
}
