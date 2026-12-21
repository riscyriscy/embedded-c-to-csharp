using UnityEngine;

namespace Fidus.Unity
{
    /// <summary>Scales a bar between 20 and 40 degrees C from the latest sample. Not run in the Unity Editor.</summary>
    public sealed class TemperatureGauge : MonoBehaviour
    {
        [SerializeField] private TelemetryLink link;
        [SerializeField] private Transform bar;
        [SerializeField] private float minC = 20f;
        [SerializeField] private float maxC = 40f;

        private void Update()
        {
            if (link == null || bar == null || !link.HasSample)
            {
                return;
            }
            float t = Mathf.InverseLerp(minC, maxC, (float)link.Latest.TemperatureC);
            bar.localScale = new Vector3(1f, t, 1f);
        }
    }
}
