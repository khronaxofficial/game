using System;
using UnityEditor;
using UnityEngine;

namespace EchoShift.EditorTools
{
    /// <summary>Assigns values to private serialized fields by name (editor tooling).</summary>
    internal static class SerializedField
    {
        public static void Set(UnityEngine.Object target, string fieldName, UnityEngine.Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop == null)
                throw new InvalidOperationException($"Field '{fieldName}' not found on {target.GetType().Name}.");
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }

        public static void Set(UnityEngine.Object target, string fieldName, float value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop == null)
                throw new InvalidOperationException($"Field '{fieldName}' not found on {target.GetType().Name}.");
            prop.floatValue = value;
            so.ApplyModifiedProperties();
        }

        public static void Set(UnityEngine.Object target, string fieldName, Vector3 value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop == null)
                throw new InvalidOperationException($"Field '{fieldName}' not found on {target.GetType().Name}.");
            prop.vector3Value = value;
            so.ApplyModifiedProperties();
        }

        public static void Set(UnityEngine.Object target, string fieldName, string value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop == null)
                throw new InvalidOperationException($"Field '{fieldName}' not found on {target.GetType().Name}.");
            prop.stringValue = value;
            so.ApplyModifiedProperties();
        }
    }
}