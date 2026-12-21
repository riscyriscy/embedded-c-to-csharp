using Fidus.Protocol.Portable;
using UnityEngine;

namespace Fidus.Unity
{
    /// <summary>
    /// Owns the connection. Update() runs on the main thread and drains the queue that the background
    /// thread fills, so no Unity API is ever called from the reader thread.
    /// Not compiled or run in the Unity Editor for the book.
    /// </summary>
    public sealed class TelemetryLink : MonoBehaviour
    {
        [SerializeField] private string host = "127.0.0.1";
        [SerializeField] private int port = 5555;

        private TelemetryClient _client;

        public Telemetry Latest { get; private set; }
        public bool HasSample { get; private set; }

        private void OnEnable()
        {
            _client = new TelemetryClient(host, port);
            _client.Start();
        }

        private void Update()
        {
            while (_client.TryDequeue(out Telemetry sample))
            {
                Latest = sample;
                HasSample = true;
            }
        }

        private void OnDisable()
        {
            _client?.Dispose();
            _client = null;
        }
    }
}
