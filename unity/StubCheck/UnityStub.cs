using System;
namespace UnityEngine
{
    public class MonoBehaviour { public static implicit operator bool(MonoBehaviour m) => m != null; }
    [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeField : Attribute { }
    public struct Vector3 { public Vector3(float x, float y, float z) { } }
    public class Transform { public Vector3 localScale { get; set; } }
    public class TextMesh { public string text { get; set; } }
    public class GameObject
    {
        public bool activeSelf { get; private set; }
        public void SetActive(bool value) => activeSelf = value;
    }
    public static class Time { public static float unscaledDeltaTime => 0f; }
    public static class Mathf
    {
        public static float InverseLerp(float a, float b, float v) => (v - a) / (b - a);
        public static int RoundToInt(float f) => (int)Math.Round(f);
    }
}
