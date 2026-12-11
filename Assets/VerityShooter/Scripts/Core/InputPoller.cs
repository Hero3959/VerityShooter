using UnityEngine;

namespace VerityShooter.Core
{
    /// <summary>
    /// Samples the input facade once per frame before any gameplay script reads it.
    /// Kept as a separate component with a very low execution order so movement,
    /// weapons, the interactor and the pause logic all see the same frame data.
    /// </summary>
    [DefaultExecutionOrder(-2000)]
    public class InputPoller : MonoBehaviour
    {
        private void Update()
        {
            InputAdapter.Poll();
        }
    }
}
