using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NexusKnight.UI
{
    /// <summary>
    /// Spawns a green "+$X" credit popup at a world hit position and animates it
    /// jumping in an arc straight to the HUD Credits bar.
    /// </summary>
    public class FloatingCreditPopup : MonoBehaviour
    {
        private RectTransform _rect;
        private Text _text;

        public static void Spawn(Vector3 worldPos, int amount, RectTransform targetCreditsRect, Canvas canvas)
        {
            SpawnCustom(worldPos, amount >= 0 ? $"+${amount}" : $"-${Mathf.Abs(amount)}",
                amount >= 0 ? new Color(0.2f, 1f, 0.35f, 1f) : new Color(1f, 0.2f, 0.2f, 1f),
                targetCreditsRect, canvas);
        }

        public static void SpawnCustom(Vector3 worldPos, string label, Color color, RectTransform targetCreditsRect, Canvas canvas)
        {
            if (canvas == null) return;

            GameObject go = new GameObject($"CreditPopup_{label}");
            go.transform.SetParent(canvas.transform, false);

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(140f, 42f);

            Text txt = go.AddComponent<Text>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            txt.font = font;
            txt.fontSize = 24;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.text = label;

            FloatingCreditPopup popup = go.AddComponent<FloatingCreditPopup>();
            popup._rect = rt;
            popup._text = txt;
            popup.StartCoroutine(popup.AnimateJumpToTarget(worldPos, targetCreditsRect, canvas));
        }

        public static void SpawnDeductionAtCredits(string label, RectTransform creditsRect, Canvas canvas)
        {
            if (canvas == null) return;

            GameObject go = new GameObject($"CreditDeduction_{label}");
            go.transform.SetParent(canvas.transform, false);

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(120f, 36f);

            Text txt = go.AddComponent<Text>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            txt.font = font;
            txt.fontSize = 20;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleRight;
            txt.color = new Color(1f, 0.22f, 0.22f, 1f);
            txt.text = label;

            FloatingCreditPopup popup = go.AddComponent<FloatingCreditPopup>();
            popup._rect = rt;
            popup._text = txt;
            popup.StartCoroutine(popup.AnimateDropFromCredits(creditsRect, canvas));
        }

        private IEnumerator AnimateDropFromCredits(RectTransform creditsRect, Canvas canvas)
        {
            RectTransform canvasRect = canvas.GetComponent<RectTransform>();
            Vector2 startLocal = new Vector2(460f, 300f);
            if (creditsRect != null)
            {
                Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(null, creditsRect.position);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, null, out startLocal);
                startLocal += new Vector2(0f, -18f);
            }

            Vector2 endLocal = startLocal + new Vector2(0f, -48f);
            const float duration = 0.85f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _rect.anchoredPosition = Vector2.Lerp(startLocal, endLocal, t);
                float punch = 1f + Mathf.Sin(t * Mathf.PI) * 0.2f;
                _rect.localScale = new Vector3(punch, punch, 1f);

                if (t > 0.55f && _text != null)
                {
                    Color c = _text.color;
                    c.a = Mathf.Lerp(1f, 0f, (t - 0.55f) / 0.45f);
                    _text.color = c;
                }
                yield return null;
            }
            Destroy(gameObject);
        }

        private IEnumerator AnimateJumpToTarget(Vector3 worldPos, RectTransform targetRect, Canvas canvas)
        {
            Camera cam = Camera.main;
            Vector2 startScreen = cam != null ? (Vector2)cam.WorldToScreenPoint(worldPos) : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            RectTransform canvasRect = canvas.GetComponent<RectTransform>();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, startScreen, null, out Vector2 startLocal);

            Vector2 endLocal = startLocal + new Vector2(0f, 120f);
            if (targetRect != null)
            {
                Vector3 targetWorld = targetRect.position;
                Vector2 targetScreen = RectTransformUtility.WorldToScreenPoint(null, targetWorld);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, targetScreen, null, out endLocal);
            }

            const float duration = 0.65f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Parabolic jump arc toward the Credits bar
                Vector2 pos = Vector2.Lerp(startLocal, endLocal, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * 70f;
                _rect.anchoredPosition = pos;

                float scale = Mathf.Lerp(1.15f, 0.75f, t);
                _rect.localScale = new Vector3(scale, scale, 1f);

                if (t > 0.7f && _text != null)
                {
                    Color c = _text.color;
                    c.a = Mathf.Lerp(1f, 0f, (t - 0.7f) / 0.3f);
                    _text.color = c;
                }

                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
