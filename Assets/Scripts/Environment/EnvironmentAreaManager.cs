using System;
using UnityEngine;

namespace NexusKnight.Environment
{
    [Serializable]
    public struct EarthAreaDefinition
    {
        public string areaName;
        public bool isNight;
        public Sprite backgroundSprite;
    }

    /// <summary>
    /// Rotates the Earth battlefield through at least 4 Day and 4 Night locations
    /// level by level as the Hero defends different sectors.
    /// </summary>
    public class EnvironmentAreaManager : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer backgroundRenderer;
        [SerializeField] private EarthAreaDefinition[] areas;

        public string CurrentAreaLabel { get; private set; } = "SECTOR 1: METRO CITY (DAY)";

        public event Action<string> OnAreaChanged;

        public void ConfigureAreas(SpriteRenderer targetRenderer, EarthAreaDefinition[] areaDefinitions)
        {
            backgroundRenderer = targetRenderer;
            areas = areaDefinitions;
        }

        public void ApplyAreaForLevel(int level)
        {
            if (areas == null || areas.Length == 0) return;

            int index = (Mathf.Max(1, level) - 1) % areas.Length;
            EarthAreaDefinition area = areas[index];

            if (backgroundRenderer != null && area.backgroundSprite != null)
            {
                backgroundRenderer.sprite = area.backgroundSprite;
                FitBackgroundToCamera(backgroundRenderer, area.backgroundSprite);
            }

            string timeTag = area.isNight ? "NIGHT" : "DAY";
            CurrentAreaLabel = $"AREA {index + 1}: {area.areaName.ToUpper()} ({timeTag})";
            OnAreaChanged?.Invoke(CurrentAreaLabel);
        }

        private static void FitBackgroundToCamera(SpriteRenderer sr, Sprite sprite)
        {
            const float camWidth = 18.2f;
            const float camHeight = 10.2f;
            Vector2 sz = sprite.bounds.size;
            if (sz.x > 0.01f && sz.y > 0.01f)
            {
                sr.transform.localScale = new Vector3(camWidth / sz.x, camHeight / sz.y, 1f);
            }
        }
    }
}
