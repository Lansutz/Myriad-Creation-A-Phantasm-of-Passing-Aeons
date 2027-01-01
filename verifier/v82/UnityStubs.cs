using System;
namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class RangeAttribute : Attribute
    {
        public RangeAttribute(float min, float max) { }
    }

    public static class Mathf
    {
        public static float Clamp(float value, float min, float max) { return value < min ? min : (value > max ? max : value); }
    }

    public static class Random
    {
        public static float Range(float min, float max) { return (min + max) * 0.5f; }
    }
}
