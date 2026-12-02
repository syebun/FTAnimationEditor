using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Utility
{
    /// <summary>
    /// GameObject 階層内の全コンポーネントのシリアライズされた参照を走査・置換する。
    /// MA / VRCFury など特定のコンポーネント型に依存しないための汎用処理。
    /// </summary>
    public static class SerializedReferenceUtility
    {
        public delegate void PropertyVisitor(Component component, SerializedProperty property);

        public static void Visit(GameObject root, PropertyVisitor visitor)
        {
            foreach (var component in root.GetComponentsInChildren<Component>(true))
            {
                if (component == null || component is Transform) continue;
                var so = new SerializedObject(component);
                var it = so.GetIterator();
                while (it.Next(true))
                {
                    visitor(component, it);
                }
            }
        }

        public static List<T> FindReferences<T>(GameObject root) where T : Object
        {
            var result = new List<T>();
            Visit(root, (c, p) =>
            {
                if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue is T t && !result.Contains(t))
                {
                    result.Add(t);
                }
            });
            return result;
        }

        /// <returns>置換した参照の数</returns>
        public static int ReplaceReferences(GameObject root, IReadOnlyDictionary<Object, Object> map)
        {
            var count = 0;
            foreach (var component in root.GetComponentsInChildren<Component>(true))
            {
                if (component == null || component is Transform) continue;
                count += ReplaceReferences(component, map);
            }
            return count;
        }

        /// <returns>置換した参照の数</returns>
        public static int ReplaceReferences(Component component, IReadOnlyDictionary<Object, Object> map)
        {
            var count = 0;
            var so = new SerializedObject(component);
            var it = so.GetIterator();
            while (it.Next(true))
            {
                if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                var value = it.objectReferenceValue;
                if (value != null && map.TryGetValue(value, out var replacement))
                {
                    it.objectReferenceValue = replacement;
                    count++;
                }
            }
            if (count > 0) so.ApplyModifiedPropertiesWithoutUndo();
            return count;
        }

        /// <summary>value を参照しているコンポーネントを列挙する。</summary>
        public static List<Component> FindComponentsReferencing(GameObject root, Object value)
        {
            var result = new List<Component>();
            Visit(root, (c, p) =>
            {
                if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == value && !result.Contains(c))
                {
                    result.Add(c);
                }
            });
            return result;
        }
    }
}
