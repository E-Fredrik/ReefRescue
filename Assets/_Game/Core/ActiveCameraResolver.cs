using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.Core
{
    public static class ActiveCameraResolver
    {
        static readonly List<Camera> Overrides = new List<Camera>();

        public static Camera Current
        {
            get
            {
                for (var i = Overrides.Count - 1; i >= 0; i--)
                {
                    var cam = Overrides[i];
                    if (!cam)
                    {
                        Overrides.RemoveAt(i);
                        continue;
                    }
                    if (cam.enabled && cam.gameObject.activeInHierarchy)
                        return cam;
                }
                return Camera.main;
            }
        }

        public static void Push(Camera cam)
        {
            if (!cam) return;
            Overrides.Remove(cam);
            Overrides.Add(cam);
        }

        public static void Pop(Camera cam)
        {
            if (!cam) return;
            Overrides.Remove(cam);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => Overrides.Clear();
    }
}
