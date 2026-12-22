using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using NexusKnight.Core;

namespace NexusKnight.UI
{
    /// <summary>
    /// Controls the opening starting animation:
    /// Guns on both sides of the screen (left & right) aiming at the Alien face in the middle,
    /// followed by a transition into the game.
    /// </summary>
    public class IntroSequenceController : MonoBehaviour
    {
        [Header("Intro Visual Elements")]
        [SerializeField] private RectTransform leftGunTransform;
        [SerializeField] private RectTransform rightGunTransform;
        [SerializeField] private RectTransform centerAlienFaceTransform;
        [SerializeField] private Image leftMuzzleFlash;
        [SerializeField] private Image rightMuzzleFlash;
        [SerializeField] private Text titleBannerText;
        [SerializeField] private Button startPlayButton;

        [Header("Animation Timings")]
        [SerializeField] private float slideInDuration = 1.4f;
        [SerializeField] private float lockOnDuration = 1.2f;

        private void Start()
        {
            if (startPlayButton != null)
            {
                startPlayButton.onClick.AddListener(OnPlayClicked);
            }

            StartCoroutine(PlayOpeningAnimation());
        }

        private IEnumerator PlayOpeningAnimation()
        {
            if (leftMuzzleFlash != null) leftMuzzleFlash.enabled = false;
            if (rightMuzzleFlash != null) rightMuzzleFlash.enabled = false;

            Vector2 leftStart = new Vector2(-620f, 0f);
            Vector2 leftEnd = new Vector2(-280f, 0f);
            Vector2 rightStart = new Vector2(620f, 0f);
            Vector2 rightEnd = new Vector2(280f, 0f);

            float elapsed = 0f;
            while (elapsed < slideInDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / slideInDuration);

                if (leftGunTransform != null)
                    leftGunTransform.anchoredPosition = Vector2.Lerp(leftStart, leftEnd, t);

                if (rightGunTransform != null)
                    rightGunTransform.anchoredPosition = Vector2.Lerp(rightStart, rightEnd, t);

                if (centerAlienFaceTransform != null)
                {
                    float scale = Mathf.Lerp(0.6f, 1.05f, t);
                    centerAlienFaceTransform.localScale = new Vector3(scale, scale, 1f);
                }

                yield return null;
            }

            // Aiming / muzzle flash pulse on both side guns aimed at the center alien face
            float pulseElapsed = 0f;
            while (pulseElapsed < lockOnDuration)
            {
                pulseElapsed += Time.deltaTime;
                bool flashOn = Mathf.FloorToInt(pulseElapsed * 10f) % 2 == 0;

                if (leftMuzzleFlash != null) leftMuzzleFlash.enabled = flashOn;
                if (rightMuzzleFlash != null) rightMuzzleFlash.enabled = flashOn;

                if (centerAlienFaceTransform != null)
                {
                    float shake = Mathf.Sin(pulseElapsed * 40f) * 4f;
                    centerAlienFaceTransform.anchoredPosition = new Vector2(shake, 0f);
                }

                yield return null;
            }

            if (leftMuzzleFlash != null) leftMuzzleFlash.enabled = false;
            if (rightMuzzleFlash != null) rightMuzzleFlash.enabled = false;

            if (centerAlienFaceTransform != null)
                centerAlienFaceTransform.anchoredPosition = Vector2.zero;

            if (titleBannerText != null)
                titleBannerText.text = "ALIEN INVASION: DEFEND EARTH TO LEVEL 100";
        }

        public void OnPlayClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartGameFromIntro();
            }
        }
    }
}
