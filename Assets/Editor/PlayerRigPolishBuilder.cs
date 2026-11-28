using System;
using ReefRescue.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ReefRescue.Editor
{
    public static class PlayerRigPolishBuilder
    {
        const string PlayerPrefabPath = "Assets/_Game/Player/Player.prefab";
        const string RescueTowPrefabPath = "Assets/_Game/Player/Prefabs/P_RescueTow.prefab";
        const string GameUiPrefabPath = "Assets/_Game/Player/UI/P_GameUI.prefab";

        [MenuItem("Reef Rescue/Polish Player Rig & Tools")]
        public static void ApplyAll()
        {
            PolishPlayerPrefab();
            PolishRescueTowPrefab();
            PolishGameUiSorting();
            AssetDatabase.SaveAssets();
        }

        static void PolishPlayerPrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var armsTf = root.transform.Find("CameraPivot/SK_DiverArms");
                if (!armsTf) throw new InvalidOperationException("SK_DiverArms missing in Player.prefab");

                // Enlarge hands slightly & lower/offset comfortably in view
                armsTf.localScale = new Vector3(1.18f, 1.18f, 1.18f);
                armsTf.localPosition = new Vector3(0f, -0.135f, 0.055f);

                // Calibrate held tools inside Left & Right hand bones
                var torch = FindChildRecursive(armsTf, "Torch");
                var cutter = FindChildRecursive(armsTf, "NetCutter");
                var torchLight = root.transform.Find("CameraPivot/TorchLight");

                if (torch)
                {
                    // Seat torch barrel squarely across closed left palm pointing forward & slightly inward
                    torch.localPosition = new Vector3(-0.008f, 0.075f, 0.028f);
                    torch.localRotation = Quaternion.Euler(72f, 12f, -10f);
                    torch.localScale = new Vector3(0.92f, 0.92f, 0.92f);
                    EditorUtility.SetDirty(torch);
                }

                if (cutter)
                {
                    // Seat net cutter handle snugly inside closed right glove palm with jaws extending forward
                    cutter.localPosition = new Vector3(0.012f, 0.078f, 0.032f);
                    cutter.localRotation = Quaternion.Euler(74f, -14f, 8f);
                    cutter.localScale = new Vector3(0.95f, 0.95f, 0.95f);
                    EditorUtility.SetDirty(cutter);
                }

                if (torchLight && torch)
                {
                    torchLight.localPosition = new Vector3(-0.22f, -0.10f, 0.62f);
                    torchLight.localRotation = Quaternion.Euler(-2f, 3f, 0f);
                    EditorUtility.SetDirty(torchLight);
                }

                // Log discovered arm/hand bones & bounds for verification
                var armNames = "";
                foreach (var tf in armsTf.GetComponentsInChildren<Transform>(true))
                    if (tf.name.ToLowerInvariant().Contains("arm") || tf.name.ToLowerInvariant().Contains("hand") || tf.name.ToLowerInvariant().Contains("wrist"))
                        armNames += tf.name + ",";
                Debug.Log($"[PlayerRigPolishBuilder] Polished SK_DiverArms scale={armsTf.localScale}, bones=[{armNames}], torch={torch?.localPosition}, cutter={cutter?.localPosition}");

                EditorUtility.SetDirty(armsTf);
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void PolishRescueTowPrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(RescueTowPrefabPath);
            try
            {
                if (!root.GetComponent<RescuePovController>())
                    root.AddComponent<RescuePovController>();

                var cam = root.transform.Find("Rig/TowCamera");
                if (cam)
                {
                    cam.localPosition = new Vector3(0f, 0.08f, -0.12f);
                    cam.localRotation = Quaternion.Euler(-16f, 8f, 0f);
                }

                var ivan = root.transform.Find("Rig/Ivan");
                if (ivan)
                {
                    ivan.localPosition = new Vector3(0.38f, -0.18f, 1.55f);
                    ivan.localRotation = Quaternion.Euler(14f, -155f, 0f);
                    ivan.localScale = Vector3.one;
                }

                var rescueFloat = root.transform.Find("Rig/RescueFloat");
                if (rescueFloat)
                {
                    rescueFloat.localPosition = new Vector3(0f, -0.26f, 0.52f);
                    rescueFloat.localRotation = Quaternion.Euler(12f, 90f, 88f);
                }

                EditorUtility.SetDirty(root);
                PrefabUtility.SaveAsPrefabAsset(root, RescueTowPrefabPath);
                Debug.Log("[PlayerRigPolishBuilder] Updated P_RescueTow with drowned-body POV RescuePovController.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void PolishGameUiSorting()
        {
            var root = PrefabUtility.LoadPrefabContents(GameUiPrefabPath);
            try
            {
                SetSort(root, "Hud", 0);
                SetSort(root, "Dialogue", 15);
                SetSort(root, "Rescue", 25);
                SetSort(root, "Menus", 50);
                PrefabUtility.SaveAsPrefabAsset(root, GameUiPrefabPath);
                Debug.Log("[PlayerRigPolishBuilder] Updated P_GameUI sortingOrders (Menus=50, Rescue=25, Dialogue=15, Hud=0).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void SetSort(GameObject root, string childName, float sortOrder)
        {
            var child = root.transform.Find(childName);
            if (!child) return;
            var doc = child.GetComponent<UIDocument>();
            if (doc)
            {
                doc.sortingOrder = sortOrder;
                EditorUtility.SetDirty(doc);
            }
        }

        static Transform FindChildRecursive(Transform root, string targetName)
        {
            foreach (var tf in root.GetComponentsInChildren<Transform>(true))
                if (tf.name == targetName) return tf;
            return null;
        }
    }
}
