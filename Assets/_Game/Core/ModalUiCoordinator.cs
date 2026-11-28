using System;
using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.Core
{
    public static class ModalUiCoordinator
    {
        static readonly List<(object owner, Action closeAction)> Stack = new List<(object, Action)>();

        public static bool HasOpenModal => Stack.Count > 0;
        public static int OpenCount => Stack.Count;

        public static void Register(object owner, Action closeAction)
        {
            if (owner == null || closeAction == null) return;
            for (var i = 0; i < Stack.Count; i++)
            {
                if (ReferenceEquals(Stack[i].owner, owner))
                {
                    Stack[i] = (owner, closeAction);
                    return;
                }
            }
            Stack.Add((owner, closeAction));
        }

        public static void Unregister(object owner)
        {
            if (owner == null) return;
            for (var i = Stack.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(Stack[i].owner, owner))
                    Stack.RemoveAt(i);
            }
        }

        public static bool TryCloseTopModal()
        {
            if (Stack.Count == 0) return false;
            var top = Stack[Stack.Count - 1];
            Stack.RemoveAt(Stack.Count - 1);
            top.closeAction?.Invoke();
            return true;
        }

        public static void CloseAllModals()
        {
            while (Stack.Count > 0)
            {
                var top = Stack[Stack.Count - 1];
                Stack.RemoveAt(Stack.Count - 1);
                top.closeAction?.Invoke();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => Stack.Clear();
    }
}
