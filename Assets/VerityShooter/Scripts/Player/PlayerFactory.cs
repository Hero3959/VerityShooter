using UnityEngine;
using VerityShooter.Core;

namespace VerityShooter.Player
{
    /// <summary>Assembles the first-person player rig at runtime.</summary>
    public static class PlayerFactory
    {
        public static PlayerController Create(Vector3 position, Camera camera, GameSettings settings)
        {
            GameObject root = new GameObject("Player");
            root.tag = "Player";
            root.transform.position = position;

            CharacterController controller = root.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.34f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.slopeLimit = 52f;
            controller.stepOffset = 0.4f;
            controller.skinWidth = 0.025f;
            controller.minMoveDistance = 0f;

            PlayerHealth health = root.AddComponent<PlayerHealth>();
            PlayerController player = root.AddComponent<PlayerController>();
            PlayerWeapons weapons = root.AddComponent<PlayerWeapons>();
            PlayerAbilities abilities = root.AddComponent<PlayerAbilities>();
            PlayerInteractor interactor = root.AddComponent<PlayerInteractor>();

            if (camera != null)
            {
                camera.transform.SetParent(root.transform, false);
                camera.transform.localPosition = new Vector3(0f, 1.62f, 0f);
                camera.transform.localRotation = Quaternion.identity;
                camera.nearClipPlane = 0.03f;
                camera.farClipPlane = 380f;
                camera.fieldOfView = settings != null ? settings.fieldOfView : 74f;
                if (camera.GetComponent<AudioListener>() == null) camera.gameObject.AddComponent<AudioListener>();
            }

            player.Initialize(camera, settings, health);
            weapons.Initialize(camera, player);
            abilities.Initialize(player);
            interactor.Initialize(camera);

            player.Teleport(position, 0f);
            player.ControlsEnabled = true;
            return player;
        }
    }
}
