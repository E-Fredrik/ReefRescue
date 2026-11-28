using System;
using ReefRescue.Player;
using ReefRescue.Reef;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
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

                // Enlarge hands slightly & bring slightly forward so near clip never cuts off arms
                armsTf.localScale = new Vector3(1.30f, 1.30f, 1.30f);
                armsTf.localPosition = new Vector3(0f, -0.155f, 0.135f);

                var cam = root.GetComponentInChildren<Camera>(true);
                if (cam)
                {
                    cam.nearClipPlane = 0.015f;
                    var urpCam = cam.GetComponent<UniversalAdditionalCameraData>();
                    if (urpCam)
                    {
                        urpCam.requiresDepthOption = CameraOverrideOption.On;
                        EditorUtility.SetDirty(urpCam);
                    }
                    EditorUtility.SetDirty(cam);
                }
                foreach (var smr in armsTf.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.updateWhenOffscreen = true;
                    EditorUtility.SetDirty(smr);
                }

                var swimComp = root.GetComponent<SwimController>();
                if (swimComp)
                {
                    var soSwim = new SerializedObject(swimComp);
                    SetFloatProp(soSwim, "gravity", -24f);
                    SetFloatProp(soSwim, "jumpSpeed", 9.0f);
                    SetFloatProp(soSwim, "fallGravityMultiplier", 1.25f);
                    soSwim.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(swimComp);
                }

                var playerStats = AssetDatabase.LoadAssetAtPath<PlayerStats>("Assets/_Game/Player/Data/SO_PlayerStats.asset");
                if (playerStats)
                {
                    var soStats = new SerializedObject(playerStats);
                    SetFloatProp(soStats, "landSprintDrain", 10f);
                    SetFloatProp(soStats, "swimSprintDrain", 8.5f);
                    SetFloatProp(soStats, "staminaRegen", 22f);
                    SetFloatProp(soStats, "staminaRegenDelay", 0.45f);
                    soStats.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(playerStats);
                }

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

                var rig = root.transform.Find("Rig");
                if (rig)
                {
                    var oldBoat = rig.Find("RescueBoat");
                    if (oldBoat) UnityEngine.Object.DestroyImmediate(oldBoat.gameObject);
                    var oldRope = rig.Find("TowRope");
                    if (oldRope) UnityEngine.Object.DestroyImmediate(oldRope.gameObject);

                    var boatPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/TrashBeach/Prefabs/P_FishingBoat.prefab");
                    GameObject boatGo;
                    if (boatPrefab)
                    {
                        boatGo = (GameObject)PrefabUtility.InstantiatePrefab(boatPrefab, rig);
                    }
                    else
                    {
                        boatGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        boatGo.transform.SetParent(rig, false);
                    }
                    boatGo.name = "RescueBoat";
                    boatGo.transform.localPosition = new Vector3(0f, -0.05f, 3.25f);
                    boatGo.transform.localRotation = Quaternion.identity;
                    boatGo.transform.localScale = Vector3.one;
                    foreach (var bob in boatGo.GetComponentsInChildren<BoatBob>(true))
                        UnityEngine.Object.DestroyImmediate(bob);
                    foreach (var col in boatGo.GetComponentsInChildren<Collider>(true))
                        UnityEngine.Object.DestroyImmediate(col);

                    var mr = boatGo.GetComponentsInChildren<Renderer>(true);
                    if (mr.Length > 0)
                    {
                        var b = mr[0].bounds;
                        for (var i = 1; i < mr.Length; i++) b.Encapsulate(mr[i].bounds);
                        var horizLen = Mathf.Max(b.size.x, b.size.z);
                        if (horizLen > 0.1f)
                        {
                            var scale = 3.4f / horizLen;
                            boatGo.transform.localScale = Vector3.one * scale;
                        }
                        if (b.size.x > b.size.z)
                            boatGo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    }

                    var ropeGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    ropeGo.name = "TowRope";
                    ropeGo.transform.SetParent(rig, false);
                    UnityEngine.Object.DestroyImmediate(ropeGo.GetComponent<Collider>());
                    ropeGo.transform.localPosition = new Vector3(0f, 0.10f, 1.34f);
                    ropeGo.transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
                    ropeGo.transform.localScale = new Vector3(0.04f, 0.85f, 0.04f);
                    var ropeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/TrashBeach/Materials/M_DockPlankLight.mat");
                    if (ropeMat) ropeGo.GetComponent<Renderer>().sharedMaterial = ropeMat;
                }

                var cam = root.transform.Find("Rig/TowCamera");
                if (cam)
                {
                    cam.localPosition = new Vector3(0f, 0.08f, -0.12f);
                    cam.localRotation = Quaternion.Euler(-14f, 4f, 0f);
                }

                var ivan = root.transform.Find("Rig/Ivan");
                if (ivan)
                {
                    ivan.localPosition = new Vector3(0.08f, 0.55f, 2.25f);
                    ivan.localRotation = Quaternion.Euler(8f, 180f, 0f);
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
                Debug.Log("[PlayerRigPolishBuilder] Updated P_RescueTow with Ivan rescue boat, tow rope, and drowned-body POV RescuePovController.");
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

        static void SetFloatProp(SerializedObject so, string propName, float value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.floatValue = value;
        }

        static Transform FindChildRecursive(Transform root, string targetName)
        {
            foreach (var tf in root.GetComponentsInChildren<Transform>(true))
                if (tf.name == targetName) return tf;
            return null;
        }
    }
}
