using System;
using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.Core
{
    public static class ModalUiCoordinator
    {
        static readonly List<(object owner, Action closeAction)> Stack = new List<(object, Action)>();

        public static bool HasOpenModal
        {
            get
            {
                PruneDeadOwners();
                return Stack.Count > 0;
            }
        }

        public static int OpenCount
        {
            get
            {
                PruneDeadOwners();
                return Stack.Count;
            }
        }

        public static void Register(object owner, Action closeAction)
        {
            if (owner == null || closeAction == null) return;
            PruneDeadOwners();
            for (var i = Stack.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(Stack[i].owner, owner))
                    Stack.RemoveAt(i);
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
            PruneDeadOwners();
            if (Stack.Count == 0) return false;
            var top = Stack[Stack.Count - 1];
            Stack.RemoveAt(Stack.Count - 1);
            top.closeAction?.Invoke();
            return true;
        }

        public static void CloseAllModals()
        {
            PruneDeadOwners();
            while (Stack.Count > 0)
            {
                var top = Stack[Stack.Count - 1];
                Stack.RemoveAt(Stack.Count - 1);
                top.closeAction?.Invoke();
                PruneDeadOwners();
            }
        }

        static void PruneDeadOwners()
        {
            for (var i = Stack.Count - 1; i >= 0; i--)
            {
                if (Stack[i].owner is UnityEngine.Object uo && !uo)
                    Stack.RemoveAt(i);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => Stack.Clear();
    }
}
