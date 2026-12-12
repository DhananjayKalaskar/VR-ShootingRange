
using UnityEngine;
using UnityEngine.InputSystem;

namespace VRRange.Interaction
{
    public class XRRigController : MonoBehaviour
    {
        [Header("Rig References")]
        [SerializeField] private Transform cameraOffset;
        [SerializeField] private Transform headTransform;
        [SerializeField] private Renderer vignetteRenderer;

        [Header("Height & Comfort Settings")]
        [SerializeField] private float standingHeight = 1.36f;
        [SerializeField] private float seatedHeight = 0.95f;
        [SerializeField] private float snapTurnAngle = 45f;
        [SerializeField] private float smoothTurnSpeed = 90f;

        [Header("Runtime Mode Flags")]
        [SerializeField] private bool isSeatedMode;
        [SerializeField] private bool useSmoothTurn;
        [SerializeField] private bool useComfortVignette = true;
        [SerializeField] private bool isLeftHanded;

        [Header("Desktop No-Headset Simulation")]
        [SerializeField] private bool enableDesktopFallback = true;
        [SerializeField] private float desktopMoveSpeed = 3.0f;
        [SerializeField] private float mouseLookSensitivity = 0.15f;

        private float _snapCooldown;
        private float _desktopYaw;
        private float _desktopPitch;
        private Material _vignetteMat;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public bool IsLeftHanded => isLeftHanded;
        public bool IsSeatedMode => isSeatedMode;

        private void Awake()
        {
            ApplyFloorOffset();
            if (vignetteRenderer != null)
            {
                _vignetteMat = vignetteRenderer.material;
                SetVignetteAlpha(0f);
            }
        }

        public void SetSeatedMode(bool seated)
        {
            isSeatedMode = seated;
            ApplyFloorOffset();
        }

        public void SetLeftHandedMode(bool leftHanded) => isLeftHanded = leftHanded;
        public void SetSmoothTurn(bool smooth) => useSmoothTurn = smooth;
        public void SetComfortVignette(bool enabled) => useComfortVignette = enabled;

        private void ApplyFloorOffset()
        {
            if (cameraOffset == null) return;
            Vector3 pos = cameraOffset.localPosition;
            pos.y = isSeatedMode ? seatedHeight : standingHeight;
            cameraOffset.localPosition = pos;
        }

        private void Update()
        {
            HandleTurning(ReadTurnInput());
            if (enableDesktopFallback)
                HandleDesktopFallbackMovement();
        }

        private float ReadTurnInput()
        {
            float turn = 0f;
            if (Gamepad.current != null)
                turn = Gamepad.current.rightStick.x.ReadValue();

            if (Keyboard.current != null)
            {
                if (Keyboard.current.qKey.isPressed) turn -= 1f;
                if (Keyboard.current.eKey.isPressed) turn += 1f;
            }
            return turn;
        }

        private void HandleTurning(float turnInput)
        {
            if (_snapCooldown > 0f) _snapCooldown -= Time.deltaTime;

            if (useSmoothTurn)
            {
                if (Mathf.Abs(turnInput) > 0.15f)
                {
                    transform.Rotate(0f, turnInput * smoothTurnSpeed * Time.deltaTime, 0f);
                    SetVignetteAlpha(useComfortVignette ? 0.55f : 0f);
                }
                else
                {
                    SetVignetteAlpha(0f);
                }
            }
            else
            {
                SetVignetteAlpha(0f);
                if (_snapCooldown <= 0f && Mathf.Abs(turnInput) > 0.6f)
                {
                    transform.Rotate(0f, Mathf.Sign(turnInput) * snapTurnAngle, 0f);
                    _snapCooldown = 0.25f;
                }
            }
        }

        private void HandleDesktopFallbackMovement()
        {
            if (Keyboard.current == null || Mouse.current == null) return;

            if (Keyboard.current.cKey.wasPressedThisFrame) SetSeatedMode(!isSeatedMode);
            if (Keyboard.current.vKey.wasPressedThisFrame) SetSmoothTurn(!useSmoothTurn);

            if (Mouse.current.rightButton.isPressed)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                _desktopYaw += delta.x * mouseLookSensitivity;
                _desktopPitch = Mathf.Clamp(_desktopPitch - delta.y * mouseLookSensitivity, -80f, 80f);
                headTransform.localRotation = Quaternion.Euler(_desktopPitch, _desktopYaw, 0f);
            }

            Vector3 move = Vector3.zero;
            if (Keyboard.current.wKey.isPressed) move += headTransform.forward;
            if (Keyboard.current.sKey.isPressed) move -= headTransform.forward;
            if (Keyboard.current.aKey.isPressed) move -= headTransform.right;
            if (Keyboard.current.dKey.isPressed) move += headTransform.right;
            move.y = 0f;

            if (move.sqrMagnitude > 0.001f)
                transform.position += move.normalized * (desktopMoveSpeed * Time.deltaTime);
        }

        private void SetVignetteAlpha(float alpha)
        {
            if (_vignetteMat == null) return;
            Color c = _vignetteMat.GetColor(BaseColorId);
            c.a = alpha;
            _vignetteMat.SetColor(BaseColorId, c);
        }
    }
}

