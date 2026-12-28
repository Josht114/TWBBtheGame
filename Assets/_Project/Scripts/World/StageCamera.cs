using Unity.Cinemachine;
using UnityEngine;

namespace Oil.World
{
    /// <summary>
    /// Looks at the stage from the open side. The colder the player character gets, the higher
    /// and farther away it stands.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public class StageCamera : MonoBehaviour
    {
        private static readonly Vector3 MapPosition = new Vector3(0, 17f, -11.5f);
        private const float MapPitch = 57f;

        private Vector3 focus;
        private float distance = 9f;
        private float pitch = 20f;
        private bool snap = true;

        public string Shot { get; set; } = "normal";
        public float Coldness { get; set; }
        public Vector3 Target { get; set; }

        /// <summary>Looks down on the land map in place of the stage.</summary>
        public bool Map { get; set; }

        public void Cut() => snap = true;

        private void LateUpdate()
        {
            if (Map)
            {
                transform.SetPositionAndRotation(MapPosition, Quaternion.Euler(MapPitch, 0, 0));
                snap = true;
                return;
            }
            float wantDistance = 8f + 5f * Coldness, wantPitch = 16f + 22f * Coldness;
            if (Shot == "close") { wantDistance *= 0.62f; wantPitch *= 0.7f; }
            if (Shot == "wide") { wantDistance *= 1.9f; wantPitch += 6f; }
            if (Shot == "high") { wantDistance *= 1.7f; wantPitch = 62f; }

            float blend = snap ? 1f : 1f - Mathf.Exp(-3f * Time.deltaTime);
            snap = false;
            focus = Vector3.Lerp(focus, Target + Vector3.up * 1.2f, blend);
            distance = Mathf.Lerp(distance, wantDistance, blend);
            pitch = Mathf.Lerp(pitch, wantPitch, blend);
            Quaternion turn = Quaternion.Euler(pitch, 0, 0);
            transform.SetPositionAndRotation(focus - turn * Vector3.forward * distance, turn);
        }
    }
}
