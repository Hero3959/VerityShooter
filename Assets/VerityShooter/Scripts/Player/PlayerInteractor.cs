using UnityEngine;
using VerityShooter.Core;

namespace VerityShooter.Player
{
    public class PlayerInteractor : MonoBehaviour
    {
        public IInteractable Current { get; private set; }
        public Camera Camera { get; private set; }
        public float Range { get; set; } = 3.2f;

        public void Initialize(Camera camera)
        {
            Camera = camera;
        }

        private void Update()
        {
            if (Camera == null) return;
            if (GameRoot.Instance == null || GameRoot.Instance.State != GameState.Playing)
            {
                Current = null;
                return;
            }

            if (Physics.Raycast(Camera.transform.position, Camera.transform.forward, out RaycastHit hit, Range, ~0, QueryTriggerInteraction.Collide))
            {
                IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
                Current = interactable;
            }
            else
            {
                Current = null;
            }

            if (InputAdapter.InteractPressed && Current != null && Current.CanInteract)
            {
                Current.Interact(GameRoot.Instance.Player);
            }
        }
    }

    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract { get; }
        void Interact(PlayerController player);
    }
}
