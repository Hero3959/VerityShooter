using UnityEngine;

namespace VerityShooter.World
{
    public class CloudDrift : MonoBehaviour
    {
        public float Speed = 1.1f;
        public float Limit = 190f;

        private void Update()
        {
            Vector3 position = transform.position;
            position.x += Speed * Time.deltaTime;
            if (position.x > Limit) position.x = -Limit;
            transform.position = position;
        }
    }
}
