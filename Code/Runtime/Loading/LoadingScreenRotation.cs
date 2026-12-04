using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    public class LoadingScreenRotation : MonoBehaviour
    {
        [Header("Rotation Settings")]
        public float upSpeed = 50f;
        public float rightSpeed = 80f;
        public float forwardSpeed = 80f;

        void Update()
        {
            transform.Rotate(Vector3.up, upSpeed * Time.deltaTime);
            transform.Rotate(Vector3.right, rightSpeed * Time.deltaTime);
            transform.Rotate(Vector3.forward, forwardSpeed * Time.deltaTime);
        }
    }
}
