using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Utility
{
    /// <summary>
    /// 指定した型を実装する具象クラスを TypeCache から集めてインスタンス化する。
    /// 規格・マッチング戦略・一括編集操作・タブなど、「クラスを追加するだけで拡張できる」仕組みの土台。
    /// このツールのアセンブリ（Assets/Syebun/FaceTrackingAnimationEditor 配下のコード）にあるクラスだけを対象にする。
    /// </summary>
    public static class TypeInstanceCollector
    {
        private static readonly System.Reflection.Assembly OwnAssembly = typeof(TypeInstanceCollector).Assembly;

        public static List<Type> GetConcreteTypes<T>()
        {
            var result = new List<Type>();
            foreach (var type in TypeCache.GetTypesDerivedFrom<T>())
            {
                if (type.Assembly != OwnAssembly) continue; // 配下以外のコードは使わない
                if (type.IsAbstract || type.IsInterface || type.ContainsGenericParameters) continue;
                if (type.GetConstructor(Type.EmptyTypes) == null) continue;
                result.Add(type);
            }
            return result;
        }

        public static List<T> CreateInstances<T>() where T : class
        {
            var result = new List<T>();
            foreach (var type in GetConcreteTypes<T>())
            {
                var instance = CreateInstance<T>(type);
                if (instance != null) result.Add(instance);
            }
            return result;
        }

        public static T CreateInstance<T>(Type type) where T : class
        {
            try
            {
                return Activator.CreateInstance(type) as T;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return null;
            }
        }
    }
}
