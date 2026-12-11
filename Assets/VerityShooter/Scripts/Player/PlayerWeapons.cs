using System;
using UnityEngine;
using VerityShooter.Audio;
using VerityShooter.Combat;
using VerityShooter.Core;
using VerityShooter.Utils;

namespace VerityShooter.Player
{
    /// <summary>
    /// Six hitscan weapons from the original game: pistol, SMG, shotgun, rifle, sniper
    /// and minigun. Ammo is per-magazine with infinite reserve (the original only tracked
    /// magazines), and recoil feeds the player camera.
    /// </summary>
    public class PlayerWeapons : MonoBehaviour
    {
        public int CurrentSlot { get; private set; }
        public int CurrentAmmo => CurrentSlot >= 0 && CurrentSlot < _ammo.Length ? _ammo[CurrentSlot] : 0;
        public bool IsReloading { get; private set; }
        public WeaponDefinition CurrentDefinition =>
            CurrentSlot >= 0 && CurrentSlot < GameContent.Weapons.Count ? GameContent.Weapons[CurrentSlot] : null;

        private int CurrentLevel
        {
            get
            {
                if (GameRoot.Instance != null && GameRoot.Instance.Save != null) return GameRoot.Instance.Save.GetWeaponLevel(CurrentSlot);
                return 1;
            }
        }

        public event Action AmmoChanged;

        private Camera _camera;
        private PlayerController _player;
        private CameraShake _shake;
        private GameObject[] _models;
        private Transform[] _muzzles;
        private Vector3[] _basePositions;
        private Quaternion[] _baseRotations;
        private int[] _ammo;

        private float _fireTimer;
        private float _reloadTimer;
        private float _kick;
        private float _reloadAnim;
        private float _swayX;
        private float _swayY;
        private float _muzzleLightTimer;
        private Light _muzzleLight;
        private bool _initialised;

        public void Initialize(Camera camera, PlayerController player)
        {
            _camera = camera;
            _player = player;
            _shake = camera != null ? camera.GetComponent<CameraShake>() : null;
            int slotCount = GameContent.Weapons.Count;
            _models = new GameObject[slotCount];
            _muzzles = new Transform[slotCount];
            _basePositions = new Vector3[slotCount];
            _baseRotations = new Quaternion[slotCount];
            _ammo = new int[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                WeaponDefinition definition = GameContent.Weapons[i];
                _ammo[i] = definition.MagazineAtLevel(GameRoot.Instance != null ? GameRoot.Instance.Save.GetWeaponLevel(i) : 1);
                Transform muzzle;
                GameObject model = ViewmodelBuilder.Build(definition, camera.transform, out muzzle);
                model.SetActive(false);
                _models[i] = model;
                _muzzles[i] = muzzle;
                _basePositions[i] = model.transform.localPosition;
                _baseRotations[i] = model.transform.localRotation;
            }
            CurrentSlot = 0;
            _initialised = true;
            RefreshUnlocks();
            SetModelActive();

            // Muzzle flash light.
            GameObject lightGo = new GameObject("MuzzleLight");
            lightGo.transform.SetParent(camera.transform, false);
            lightGo.transform.localPosition = Vector3.zero;
            _muzzleLight = lightGo.AddComponent<Light>();
            _muzzleLight.type = LightType.Point;
            _muzzleLight.range = 6f;
            _muzzleLight.intensity = 0f;
            _muzzleLight.shadows = LightShadows.None;
        }

        public bool IsSlotUnlocked(int slot)
        {
            if (slot == 0) return true;
            if (slot < 0 || slot >= _models.Length) return false;
            return GameRoot.Instance != null && GameRoot.Instance.Save != null &&
                   GameRoot.Instance.Save.IsWeaponUnlocked(slot);
        }

        public void RefreshUnlocks()
        {
            if (!_initialised) return;
            if (!IsSlotUnlocked(CurrentSlot)) CurrentSlot = 0;
            SetModelActive();
            AmmoChanged?.Invoke();
        }

        public void RefillAll()
        {
            for (int i = 0; i < _ammo.Length; i++)
            {
                WeaponDefinition definition = GameContent.Weapons[i];
                _ammo[i] = definition.MagazineAtLevel(GameRoot.Instance != null ? GameRoot.Instance.Save.GetWeaponLevel(i) : 1);
            }
            IsReloading = false;
            _reloadTimer = 0f;
            AmmoChanged?.Invoke();
        }

        public bool TrySwitch(int slot)
        {
            if (!_initialised || slot < 0 || slot >= _models.Length) return false;
            if (!IsSlotUnlocked(slot))
            {
                WeaponDefinition definition = GameContent.Weapons[slot];
                GameRoot.Instance?.Notify("«" + definition.displayName + "» ещё не куплено в арсенале.");
                return false;
            }
            if (slot == CurrentSlot) return true;

            IsReloading = false;
            _reloadTimer = 0f;
            _reloadAnim = 0f;
            CurrentSlot = slot;
            SetModelActive();
            AudioManager.Instance?.PlaySfx("switch", 0.45f, UnityEngine.Random.Range(0.95f, 1.1f));
            AmmoChanged?.Invoke();
            return true;
        }

        private void SetModelActive()
        {
            for (int i = 0; i < _models.Length; i++)
            {
                if (_models[i] != null) _models[i].SetActive(i == CurrentSlot);
            }
            if (_models[CurrentSlot] != null)
            {
                _models[CurrentSlot].transform.localPosition = _basePositions[CurrentSlot];
                _models[CurrentSlot].transform.localRotation = _baseRotations[CurrentSlot];
            }
        }

        private void Update()
        {
            if (!_initialised || _player == null || _camera == null) return;
            if (!_player.ControlsEnabled || _player.Health == null || !_player.Health.IsAlive) return;

            int requested = InputAdapter.WeaponSlotPressed;
            if (requested >= 0) TrySwitch(requested);

            if (InputAdapter.ReloadPressed) StartReload();

            // Smooth weapon sway following mouse look.
            Vector2 look = InputAdapter.Look;
            _swayX = Mathf.Lerp(_swayX, -look.x * 0.015f, 1f - Mathf.Exp(-10f * Time.deltaTime));
            _swayY = Mathf.Lerp(_swayY, -look.y * 0.01f, 1f - Mathf.Exp(-10f * Time.deltaTime));

            if (_fireTimer > 0f) _fireTimer -= Time.deltaTime;

            if (_muzzleLightTimer > 0f)
            {
                _muzzleLightTimer -= Time.deltaTime;
                _muzzleLight.intensity = Mathf.Lerp(0f, 8f, _muzzleLightTimer / 0.05f);
            }

            if (IsReloading)
            {
                _reloadTimer -= Time.deltaTime;
                if (_reloadTimer <= 0f) FinishReload();
            }
            else if (_fireTimer <= 0f)
            {
                WeaponDefinition definition = CurrentDefinition;
                if (definition != null)
                {
                    bool wantFire = definition.automatic ? InputAdapter.FireHeld : InputAdapter.FirePressed;
                    if (wantFire) Fire(definition);
                }
            }

            UpdateViewmodel();
        }

        private void StartReload()
        {
            WeaponDefinition definition = CurrentDefinition;
            if (definition == null || IsReloading) return;
            if (CurrentAmmo >= definition.MagazineAtLevel(CurrentLevel)) return;
            IsReloading = true;
            _reloadTimer = definition.reloadTime;
            _fireTimer = Mathf.Max(_fireTimer, 0.12f);
            AudioManager.Instance?.PlaySfx("reload", 0.55f, UnityEngine.Random.Range(0.96f, 1.04f));
            AmmoChanged?.Invoke();
        }

        private void FinishReload()
        {
            WeaponDefinition definition = CurrentDefinition;
            IsReloading = false;
            _reloadTimer = 0f;
            if (definition != null) _ammo[CurrentSlot] = definition.MagazineAtLevel(CurrentLevel);
            AmmoChanged?.Invoke();
        }

        private void Fire(WeaponDefinition definition)
        {
            if (IsReloading) return;
            if (CurrentAmmo <= 0)
            {
                AudioManager.Instance?.PlaySfx("click", 0.45f, 0.8f);
                StartReload();
                return;
            }

            _ammo[CurrentSlot] = Mathf.Max(0, _ammo[CurrentSlot] - 1);
            _fireTimer = definition.fireInterval;
            _kick = 1f;
            _player.AddRecoil(definition.recoilPitch, UnityEngine.Random.Range(-definition.recoilYaw, definition.recoilYaw));
            if (_shake != null) _shake.Shake(definition.slot >= 4 ? 0.2f : 0.08f, 0.09f);

            Vector3 origin = _camera.transform.position + _camera.transform.forward * 0.12f;
            Vector3 muzzlePosition = _muzzles[CurrentSlot] != null ? _muzzles[CurrentSlot].position : origin;
            VFXManager.Instance?.MuzzleFlash(muzzlePosition, _camera.transform.forward);
            StartMuzzleLight();

            AudioManager.Instance?.PlaySfx("shot" + definition.soundIndex, 0.7f,
                UnityEngine.Random.Range(0.95f, 1.05f));
            if (definition.pellets > 1)
            {
                AudioManager.Instance?.PlaySfx("shot2", 0.35f, UnityEngine.Random.Range(0.9f, 1f));
            }

            float damage = definition.DamageAtLevel(CurrentLevel);
            for (int pellet = 0; pellet < definition.pellets; pellet++)
            {
                Vector3 direction = _camera.transform.forward;
                if (definition.spread > 0.0001f)
                {
                    Vector2 circle = UnityEngine.Random.insideUnitCircle * definition.spread;
                    direction += _camera.transform.right * circle.x + _camera.transform.up * circle.y;
                    direction.Normalize();
                }

                Ray ray = new Ray(origin, direction);
                Vector3 end = origin + direction * definition.range;
                if (Physics.Raycast(ray, out RaycastHit hit, definition.range, ~0, QueryTriggerInteraction.Ignore))
                {
                    end = hit.point;
                    IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                    if (damageable != null && damageable.IsAlive)
                    {
                        damageable.TakeDamage(new DamageInfo(damage, hit.point, direction,
                            gameObject, true, false));
                        VFXManager.Instance?.Impact(hit.point, hit.normal, new Color(1f, 0.82f, 0.3f));
                    }
                    else
                    {
                        VFXManager.Instance?.Impact(hit.point, hit.normal);
                    }
                }

                if (pellet < 3 || definition.pellets == 1)
                {
                    VFXManager.Instance?.Tracer(muzzlePosition, end, new Color(1f, 0.86f, 0.34f));
                }
            }

            AmmoChanged?.Invoke();
            if (CurrentAmmo <= 0) StartReload();
        }

        private void StartMuzzleLight()
        {
            _muzzleLightTimer = 0.05f;
            _muzzleLight.intensity = 8f;
            _muzzleLight.color = new Color(1f, 0.7f, 0.3f);
        }

        private void UpdateViewmodel()
        {
            GameObject model = _models[CurrentSlot];
            if (model == null) return;

            _kick = Mathf.MoveTowards(_kick, 0f, Time.deltaTime * 7.5f);
            _reloadAnim = Mathf.MoveTowards(_reloadAnim, IsReloading ? 1f : 0f, Time.deltaTime * 8f);

            Vector3 target = _basePositions[CurrentSlot] +
                             new Vector3(_swayX + 0.012f * _kick - 0.1f * _reloadAnim,
                                         _swayY - 0.13f * _kick + 0.02f * _reloadAnim,
                                         -0.1f * _kick);
            Quaternion targetRotation = _baseRotations[CurrentSlot] *
                                        Quaternion.Euler(_swayY * 15f - 5f * _kick - 22f * _reloadAnim,
                                                        _swayX * 15f + 6f * _kick,
                                                        8f * _reloadAnim);

            model.transform.localPosition = Vector3.Lerp(model.transform.localPosition, target,
                1f - Mathf.Exp(-16f * Time.deltaTime));
            model.transform.localRotation = Quaternion.Slerp(model.transform.localRotation, targetRotation,
                1f - Mathf.Exp(-16f * Time.deltaTime));
        }
    }
}
