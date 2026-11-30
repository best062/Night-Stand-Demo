using UnityEngine;

namespace NightStand.Core
{
    /// <summary>
    /// เอฟเฟกต์หมุนและลอยขึ้น-ลงเบาๆ ให้กับกรอบ Waypoint เรืองแสง เพื่อดึงดูดสายตาผู้เล่น
    /// </summary>
    public class WaypointBeaconEffect : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 0.05f;
        [SerializeField] private float bobFrequency = 2.6f;
        [SerializeField] private float rotateSpeed = 65f;
        [SerializeField] private bool spinAroundY = true;

        private Vector3 baseLocalPos;
        private bool initialized;

        private void OnEnable()
        {
            if (!initialized)
            {
                baseLocalPos = transform.localPosition;
                initialized = true;
            }
        }

        private void Update()
        {
            if (initialized)
            {
                float yOffset = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
                transform.localPosition = baseLocalPos + new Vector3(0f, yOffset, 0f);
            }

            if (spinAroundY)
            {
                transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.Self);
            }
        }
    }
}
