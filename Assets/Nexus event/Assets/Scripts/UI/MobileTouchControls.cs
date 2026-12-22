using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace NexusKnight.UI
{
    /// <summary>
    /// Cross-device on-screen Virtual Joystick & Fire/Boost controls for Mobile and Tablet.
    /// Automatically activates when touch input is supported or used, while staying out of the way on desktop.
    /// </summary>
    public class MobileTouchControls : MonoBehaviour
    {
        public static MobileTouchControls Instance { get; private set; }

        public Vector2 MoveInput { get; private set; }
        public bool IsFiring { get; private set; }
        public bool IsBoosting { get; private set; }

        [SerializeField] private RectTransform joystickBase;
        [SerializeField] private RectTransform joystickKnob;
        [SerializeField] private GameObject fireButtonGo;
        [SerializeField] private GameObject boostButtonGo;
        private float _joystickRadius = 55f;

        private void Awake()
        {
            Instance = this;

            bool showTouch = Application.isMobilePlatform
#if ENABLE_INPUT_SYSTEM
                || Touchscreen.current != null
#else
                || Input.touchSupported
#endif
                ;
            gameObject.SetActive(showTouch);
            WireControls();
        }

        private void WireControls()
        {
            if (joystickBase != null)
            {
                var joyHandler = joystickBase.GetComponent<JoystickTouchHandler>() ?? joystickBase.gameObject.AddComponent<JoystickTouchHandler>();
                joyHandler.OnStickMoved += dir =>
                {
                    MoveInput = dir;
                    if (joystickKnob != null)
                        joystickKnob.anchoredPosition = dir * _joystickRadius;
                };
            }

            if (fireButtonGo != null)
            {
                var fireHandler = fireButtonGo.GetComponent<HoldButtonHandler>() ?? fireButtonGo.AddComponent<HoldButtonHandler>();
                fireHandler.OnHoldChanged += held => IsFiring = held;
            }

            if (boostButtonGo != null)
            {
                var boostHandler = boostButtonGo.GetComponent<HoldButtonHandler>() ?? boostButtonGo.AddComponent<HoldButtonHandler>();
                boostHandler.OnHoldChanged += held => IsBoosting = held;
            }
        }
    }

    public class JoystickTouchHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public System.Action<Vector2> OnStickMoved;
        private RectTransform _rt;

        private void Awake() => _rt = GetComponent<RectTransform>();

        public void OnPointerDown(PointerEventData eventData) => UpdateStick(eventData);
        public void OnDrag(PointerEventData eventData) => UpdateStick(eventData);

        public void OnPointerUp(PointerEventData eventData)
        {
            OnStickMoved?.Invoke(Vector2.zero);
        }

        private void UpdateStick(PointerEventData eventData)
        {
            if (_rt == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rt, eventData.position, eventData.pressEventCamera, out Vector2 local);
            float radius = Mathf.Max(20f, _rt.sizeDelta.x * 0.4f);
            Vector2 clamped = Vector2.ClampMagnitude(local / radius, 1f);
            OnStickMoved?.Invoke(clamped);
        }
    }

    public class HoldButtonHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public System.Action<bool> OnHoldChanged;
        public void OnPointerDown(PointerEventData eventData) => OnHoldChanged?.Invoke(true);
        public void OnPointerUp(PointerEventData eventData) => OnHoldChanged?.Invoke(false);
        public void OnPointerExit(PointerEventData eventData) => OnHoldChanged?.Invoke(false);
    }
}
