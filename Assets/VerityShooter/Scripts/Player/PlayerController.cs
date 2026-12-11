using UnityEngine;
using VerityShooter.Audio;
using VerityShooter.Combat;
using VerityShooter.Core;
using VerityShooter.Utils;

namespace VerityShooter.Player
{
    public class PlayerController : MonoBehaviour
    {
        public Camera Camera { get; private set; }
        public CharacterController Controller { get; private set; }
        public PlayerHealth Health { get; private set; }
        public PlayerWeapons Weapons { get; private set; }
        public PlayerAbilities Abilities { get; private set; }
        public PlayerInteractor Interactor { get; private set; }

        public bool ControlsEnabled { get; set; }
        public float AbilitySpeedMultiplier { get; set; } = 1f;

        private GameSettings _settings;
        private CameraShake _shake;
        private float _yaw;
        private float _pitch;
        private float _velocityY;
        private float _coyote;
        private float _jumpBuffer;
        private bool _grounded;
        private float _stepDistance;
        private float _bobTime;
        private float _landingDip;
        private float _recoilPitch;
        private float _recoilYaw;
        private float _cameraHeight = 1.62f;
        private float _targetCameraHeight = 1.62f;
        private bool _crouched;
        private float _baseFov = 74f;

        public void Initialize(Camera cam, GameSettings settings, PlayerHealth health)
        {
            Camera = cam;
            _settings = settings;
            Health = health;
            Controller = GetComponent<CharacterController>();
            _shake = cam.GetComponent<CameraShake>();
            _baseFov = settings.fieldOfView;
            cam.fieldOfView = _baseFov;
            _cameraHeight = 1.62f;
            _targetCameraHeight = 1.62f;
            if (cam.transform.parent == transform) cam.transform.localPosition = new Vector3(0f, _cameraHeight, 0f);

            _yaw = transform.eulerAngles.y;
            _pitch = 0f;
        }

        public void SetYaw(float yaw)
        {
            _yaw = yaw;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        public void Teleport(Vector3 position, float yaw = 0f)
        {
            if (Controller != null) Controller.enabled = false;
            transform.position = position;
            _yaw = yaw;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _velocityY = 0f;
            if (Controller != null) Controller.enabled = true;
            if (Camera != null) Camera.transform.localPosition = new Vector3(0f, _cameraHeight, 0f);
        }

        public void AddRecoil(float pitchDegrees, float yawDegrees)
        {
            _recoilPitch += pitchDegrees;
            _recoilYaw += yawDegrees;
        }

        private void Update()
        {
            if (!ControlsEnabled || Health == null || !Health.IsAlive)
            {
                ApplyCamera();
                return;
            }

            if (Camera == null) return;
            UpdateLook();
            UpdateMovement();
            UpdateCamera();
        }

        private void UpdateLook()
        {
            Vector2 look = InputAdapter.Look;
            float sensitivityX = 0.105f * (_settings != null ? _settings.Sensitivity : 1f);
            float sensitivityY = 0.105f * (_settings != null ? _settings.VerticalSensitivity : 1f);
            _yaw += look.x * sensitivityX;
            float pitchDelta = look.y * sensitivityY * ((_settings != null && _settings.invertY) ? 1f : -1f);
            _pitch = Mathf.Clamp(_pitch + pitchDelta, -88f, 88f);

            // Recoil accumulates onto the view and recovers smoothly.
            _recoilPitch = Mathf.Lerp(_recoilPitch, 0f, 1f - Mathf.Exp(-9f * Time.deltaTime));
            _recoilYaw = Mathf.Lerp(_recoilYaw, 0f, 1f - Mathf.Exp(-12f * Time.deltaTime));
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        private void UpdateMovement()
        {
            Vector2 input = InputAdapter.Move;
            if (input.sqrMagnitude > 1f) input.Normalize();
            bool sprint = InputAdapter.SprintHeld && !_crouched;
            bool wantCrouch = InputAdapter.CrouchHeld;

            if (wantCrouch) SetCrouch(true);
            else if (_crouched && CanStand()) SetCrouch(false);

            float slow = CombatRegistry.SlowMultiplier(transform.position);
            float speed = _crouched ? 2.6f : (sprint ? 8.2f : 5.2f);
            speed *= Mathf.Clamp(AbilitySpeedMultiplier, 0.2f, 2f) * slow;

            Vector3 wish = transform.right * input.x + transform.forward * input.y;
            float accel = _grounded ? 14f : 4f;
            Vector3 current = Controller.velocity;
            Vector3 target = wish * speed;
            Vector3 planar = Vector3.Lerp(new Vector3(current.x, 0f, current.z), target, 1f - Mathf.Exp(-accel * Time.deltaTime));

            if (Controller.isGrounded)
            {
                _grounded = true;
                _coyote = 0.12f;
                if (_velocityY < 0f) _velocityY = -2.5f;
            }
            else
            {
                _grounded = false;
                _coyote -= Time.deltaTime;
            }

            if (InputAdapter.JumpPressed) _jumpBuffer = 0.12f;
            else _jumpBuffer -= Time.deltaTime;

            if (_jumpBuffer > 0f && _coyote > 0f)
            {
                _jumpBuffer = 0f;
                _coyote = 0f;
                _velocityY = 7.4f;
                _grounded = false;
                AudioManager.Instance?.PlaySfx("jump", 0.55f, Random.Range(0.95f, 1.05f));
            }

            _velocityY -= 22f * Time.deltaTime;
            Vector3 motion = new Vector3(planar.x, _velocityY, planar.z) * Time.deltaTime;
            CollisionFlags flags = Controller.Move(motion);
            if ((flags & CollisionFlags.Above) != 0 && _velocityY > 0f) _velocityY = 0f;

            bool wasGrounded = _grounded;
            _grounded = Controller.isGrounded;
            if (!wasGrounded && _grounded)
            {
                _landingDip = Mathf.Clamp01(Mathf.Abs(_velocityY) / 10f) * 0.12f;
                AudioManager.Instance?.PlaySfx("land", 0.65f, Random.Range(0.9f, 1.05f));
            }

            float planarSpeed = new Vector2(planar.x, planar.z).magnitude;
            if (_grounded && planarSpeed > 0.4f)
            {
                _bobTime += Time.deltaTime * (4.5f + planarSpeed * 0.7f);
                _stepDistance += planarSpeed * Time.deltaTime;
                if (_stepDistance > 2.3f)
                {
                    _stepDistance = 0f;
                    AudioManager.Instance?.PlaySfx("land", 0.18f, Random.Range(1.3f, 1.55f));
                }
            }
            else
            {
                _bobTime += Time.deltaTime;
            }

            _landingDip = Mathf.MoveTowards(_landingDip, 0f, Time.deltaTime * 0.6f);
        }

        private void SetCrouch(bool crouch)
        {
            if (_crouched == crouch) return;
            _crouched = crouch;
            _targetCameraHeight = crouch ? 0.98f : 1.62f;
            Controller.height = crouch ? 1.15f : 1.8f;
            Controller.center = new Vector3(0f, Controller.height * 0.5f, 0f);
        }

        private bool CanStand()
        {
            Vector3 origin = transform.position + Vector3.up * 0.55f;
            if (Physics.SphereCast(origin, 0.34f, Vector3.up, out RaycastHit hit, 1.0f, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.collider == null || hit.collider.transform.IsChildOf(transform);
            }
            return true;
        }

        private void UpdateCamera()
        {
            if (Camera == null) return;
            _cameraHeight = Mathf.Lerp(_cameraHeight, _targetCameraHeight, 1f - Mathf.Exp(-12f * Time.deltaTime));
            float bob = 0f;
            float sway = 0f;
            if (_settings == null || _settings.headBob)
            {
                float planar = new Vector2(Controller.velocity.x, Controller.velocity.z).magnitude;
                if (_grounded && planar > 0.4f)
                {
                    bob = Mathf.Sin(_bobTime) * 0.035f;
                    sway = Mathf.Cos(_bobTime * 0.5f) * 0.025f;
                }
            }
            Camera.transform.localPosition = new Vector3(sway, _cameraHeight + bob - _landingDip, 0f);
            float recoilPitch = -_recoilPitch;
            Camera.transform.localRotation = Quaternion.Euler(_pitch + recoilPitch, _recoilYaw, 0f);

            bool sprinting = InputAdapter.SprintHeld && InputAdapter.Move.y > 0.1f && !_crouched;
            float targetFov = _baseFov + (sprinting ? 5f : 0f) - (_crouched ? 2f : 0f);
            Camera.fieldOfView = Mathf.Lerp(Camera.fieldOfView, targetFov, 1f - Mathf.Exp(-7f * Time.deltaTime));
        }

        private void ApplyCamera()
        {
            if (Camera == null) return;
            Camera.transform.localRotation = Quaternion.Euler(_pitch - _recoilPitch, _recoilYaw, 0f);
        }

        public void ApplySettings(GameSettings settings)
        {
            _settings = settings;
            _baseFov = settings.fieldOfView;
        }
    }
}
