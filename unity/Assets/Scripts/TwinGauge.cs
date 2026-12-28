using System.Globalization;
using Bench.Protocol.Portable;
using UnityEngine;

namespace Bench.Unity
{
    /// <summary>
    /// Shows the temperature of a TelemetryLink as a bar and a number, and shows when
    /// the samples have stopped. Not run in the Unity Editor.
    /// </summary>
    public sealed class TwinGauge : MonoBehaviour
    {
        [SerializeField] private TelemetryLink link;
        [SerializeField] private Transform bar;
        [SerializeField] private TextMesh label;
        [SerializeField] private GameObject lostSign;
        [SerializeField] private float minC = 20f;
        [SerializeField] private float maxC = 40f;

        private TwinValue _temperature;
        private double _lastUptime = -1;
        private int _tenths = int.MinValue;

        private void Awake()
        {
            _temperature = new TwinValue(tau: 0.2, staleAfter: 1.0);
        }

        private void Update()
        {
            // Tick first: a sample that arrives in a long frame is then not counted as old.
            _temperature.Tick(Time.unscaledDeltaTime);   // real time, also while paused

            if (link.HasSample && link.Latest.UptimeSeconds != _lastUptime)
            {
                _lastUptime = link.Latest.UptimeSeconds;
                _temperature.Sample(link.Latest.TemperatureC);
            }

            lostSign.SetActive(_temperature.IsStale);

            float shown = (float)_temperature.Shown;
            bar.localScale = new Vector3(1f, Mathf.InverseLerp(minC, maxC, shown), 1f);

            int tenths = Mathf.RoundToInt(shown * 10f);
            if (tenths != _tenths)          // a new string only when the digits change
            {
                _tenths = tenths;
                label.text = (tenths / 10f).ToString("F1", CultureInfo.InvariantCulture);
            }
        }
    }
}
