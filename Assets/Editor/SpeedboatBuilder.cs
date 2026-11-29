using System;
using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.Reef;
using ReefRescue.Story;
using ReefRescue.TrashBeach;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace ReefRescue.Editor
{
    public static class SpeedboatBuilder
    {
        const string SystemRootName = "SpeedboatFerrySystem";
        const string SpeedboatPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_BaySpeedboat.prefab";
        const string MaterialsFolder = "Assets/_Game/TrashBeach/Materials";
        const string MeshesFolder = "Assets/_Game/TrashBeach/Meshes";
        const string BeaconMatPath = MaterialsFolder + "/M_SpeedboatBeacon.mat";
        const string WakeMatPath = MaterialsFolder + "/M_SpeedboatWake.mat";
        const string BeaconRingMeshPath = MeshesFolder + "/SM_SpeedboatBeaconRing.asset";
        const string SettingsPath = "Assets/_Game/TrashBeach/Data/SO_Speedboat.asset";
        const string InputActionsGuid = "052faaac586de48259a63d0c4782560b";

        [MenuItem("Reef Rescue/Build Speedboat Ferry")]
        public static void ApplyInScene()
        {
            var boatPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpeedboatPrefabPath);
            if (!boatPrefab)
                throw new InvalidOperationException($"Missing speedboat prefab at {SpeedboatPrefabPath}");

            EnsureFolder("Assets/_Game/TrashBeach", "Materials");
            EnsureFolder("Assets/_Game/TrashBeach", "Meshes");
            var beaconMat = EnsureBeaconMaterial();
            var wakeMat = EnsureWakeMaterial();
            var ringMesh = EnsureBeaconRingMesh();

            var existing = GameObject.Find(SystemRootName);
            if (existing) UnityEngine.Object.DestroyImmediate(existing);

            var systemGo = new GameObject(SystemRootName);

            var mainlandGo = new GameObject("Speedboat_MainlandDock");
            mainlandGo.transform.SetParent(systemGo.transform, false);
            mainlandGo.transform.SetPositionAndRotation(new Vector3(16.0f, 0f, 16.5f), Quaternion.identity);

            var mainlandVisual = new GameObject("VisualRoot");
            mainlandVisual.transform.SetParent(mainlandGo.transform, false);
            PrefabUtility.InstantiatePrefab(boatPrefab, mainlandVisual.transform);

            var mainlandDisembark = new GameObject("DisembarkPoint");
            mainlandDisembark.transform.SetParent(mainlandGo.transform, false);
            mainlandDisembark.transform.position = new Vector3(12.8f, 1.08f, 16.5f);

            var mainlandEndpoint = mainlandGo.AddComponent<SpeedboatEndpoint>();
            WireEndpoint(mainlandEndpoint, isZone2: false, reach: 4.6f, aimDegrees: 54f, mainlandDisembark.transform, mainlandVisual);

            var zone2Go = new GameObject("Speedboat_Zone2Anchor");
            zone2Go.transform.SetParent(systemGo.transform, false);
            zone2Go.transform.SetPositionAndRotation(new Vector3(8.0f, 0f, 136.0f), Quaternion.Euler(0f, 180f, 0f));

            var zone2Visual = new GameObject("VisualRoot");
            zone2Visual.transform.SetParent(zone2Go.transform, false);
            PrefabUtility.InstantiatePrefab(boatPrefab, zone2Visual.transform);

            var beaconGo = new GameObject("SurfaceBeaconRing");
            beaconGo.transform.SetParent(zone2Visual.transform, false);
            beaconGo.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            var mf = beaconGo.AddComponent<MeshFilter>();
            mf.sharedMesh = ringMesh;
            var mr = beaconGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = beaconMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var zone2Disembark = new GameObject("DisembarkPoint");
            zone2Disembark.transform.SetParent(zone2Go.transform, false);
            zone2Disembark.transform.position = new Vector3(5.2f, -1.05f, 136.0f);

            var zone2Endpoint = zone2Go.AddComponent<SpeedboatEndpoint>();
            WireEndpoint(zone2Endpoint, isZone2: true, reach: 6.2f, aimDegrees: 54f, zone2Disembark.transform, zone2Visual);

            var transitGo = (GameObject)PrefabUtility.InstantiatePrefab(boatPrefab, systemGo.transform);
            transitGo.name = "Speedboat_Transit";
            PrefabUtility.UnpackPrefabInstance(transitGo, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var bob in transitGo.GetComponentsInChildren<BoatBob>(true))
                UnityEngine.Object.DestroyImmediate(bob);
            foreach (var col in transitGo.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);

            var camGo = new GameObject("SpeedboatTransitCamera");
            camGo.transform.SetParent(transitGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.85f, -0.55f);
            camGo.transform.localRotation = Quaternion.Euler(9f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 900f;
            cam.depth = 11f;
            cam.enabled = false;
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.requiresDepthOption = CameraOverrideOption.On;
            camGo.SetActive(false);

            var wakeGo = new GameObject("WakeFoam");
            wakeGo.transform.SetParent(transitGo.transform, false);
            wakeGo.transform.localPosition = new Vector3(0f, 0.1f, -3.12f);
            wakeGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var wakePs = wakeGo.AddComponent<ParticleSystem>();
            ConfigureWakeParticles(wakePs, wakeMat);
            wakeGo.AddComponent<SoftParticles>();

            transitGo.SetActive(false);

            var ferry = systemGo.AddComponent<SpeedboatFerry>();
            var swim = UnityEngine.Object.FindAnyObjectByType<SwimController>(FindObjectsInactive.Include);
            var diverArms = swim ? swim.GetComponentInChildren<DiverArms>(true) : UnityEngine.Object.FindAnyObjectByType<DiverArms>(FindObjectsInactive.Include);
            var storyManager = UnityEngine.Object.FindAnyObjectByType<StoryManager>(FindObjectsInactive.Include);
            var overlays = UnityEngine.Object.FindAnyObjectByType<StoryOverlaysUi>(FindObjectsInactive.Include);
            var audioManager = UnityEngine.Object.FindAnyObjectByType<GameAudioManager>(FindObjectsInactive.Include);
            var toast = UnityEngine.Object.FindAnyObjectByType<SpillToast>(FindObjectsInactive.Include);
            var dialogue = UnityEngine.Object.FindAnyObjectByType<DialogueBox>(FindObjectsInactive.Include);
            var menus = UnityEngine.Object.FindAnyObjectByType<GameMenus>(FindObjectsInactive.Include);
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetDatabase.GUIDToAssetPath(InputActionsGuid));

            ZoneHealth lagoonZone = null;
            foreach (var zh in UnityEngine.Object.FindObjectsByType<ZoneHealth>(FindObjectsInactive.Include))
            {
                if (zh.Zone == ZoneId.Lagoon)
                {
                    lagoonZone = zh;
                    break;
                }
            }

            var so = new SerializedObject(ferry);
            so.FindProperty("mainlandEndpoint").objectReferenceValue = mainlandEndpoint;
            so.FindProperty("zone2Endpoint").objectReferenceValue = zone2Endpoint;
            so.FindProperty("transitBoat").objectReferenceValue = transitGo;
            so.FindProperty("transitCamera").objectReferenceValue = cam;
            so.FindProperty("wakeParticles").objectReferenceValue = wakePs;
            so.FindProperty("swim").objectReferenceValue = swim;
            so.FindProperty("diverArms").objectReferenceValue = diverArms;
            so.FindProperty("storyManager").objectReferenceValue = storyManager;
            so.FindProperty("lagoonZone").objectReferenceValue = lagoonZone;
            so.FindProperty("overlays").objectReferenceValue = overlays;
            so.FindProperty("audioManager").objectReferenceValue = audioManager;
            so.FindProperty("toast").objectReferenceValue = toast;
            so.FindProperty("dialogue").objectReferenceValue = dialogue;
            so.FindProperty("menus").objectReferenceValue = menus;
            so.FindProperty("actions").objectReferenceValue = actions;
            so.FindProperty("settings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SpeedboatSettings>(SettingsPath);
            so.FindProperty("sfx").objectReferenceValue = swim ? swim.GetComponent<AudioSource>() : null;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(systemGo);
            AssetDatabase.SaveAssets();
        }

        static void WireEndpoint(
            SpeedboatEndpoint endpoint,
            bool isZone2,
            float reach,
            float aimDegrees,
            Transform disembark,
            GameObject visualRoot)
        {
            var so = new SerializedObject(endpoint);
            so.FindProperty("isZone2Endpoint").boolValue = isZone2;
            so.FindProperty("interactReach").floatValue = reach;
            so.FindProperty("aimDegrees").floatValue = aimDegrees;
            so.FindProperty("disembarkPoint").objectReferenceValue = disembark;
            so.FindProperty("visualRoot").objectReferenceValue = visualRoot;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ConfigureWakeParticles(ParticleSystem ps, Material wakeMat)
        {
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 4.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startColor = new Color(0.86f, 0.97f, 1.0f, 0.85f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 45f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 24f;
            shape.radius = 0.45f;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer) renderer.sharedMaterial = wakeMat;
        }

        static Material EnsureBeaconMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(BeaconMatPath);
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, BeaconMatPath);
            }
            else if (shader && mat.shader != shader)
            {
                mat.shader = shader;
            }
            var cyan = new Color(79f / 255f, 195f / 255f, 247f / 255f, 0.85f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", cyan);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", cyan);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material EnsureWakeMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(WakeMatPath);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, WakeMatPath);
            }
            else if (shader && mat.shader != shader)
            {
                mat.shader = shader;
            }
            var foamColor = new Color(0.84f, 0.96f, 1.0f, 0.85f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", foamColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", foamColor);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Mesh EnsureBeaconRingMesh()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(BeaconRingMeshPath);
            if (mesh) return mesh;

            const int segments = 40;
            const float innerR = 2.98f;
            const float outerR = 3.15f;

            var verts = new Vector3[segments * 2];
            var norms = new Vector3[segments * 2];
            var uvs = new Vector2[segments * 2];
            var tris = new int[segments * 6];

            for (var i = 0; i < segments; i++)
            {
                var angle = (i / (float)segments) * Mathf.PI * 2f;
                var cos = Mathf.Cos(angle);
                var sin = Mathf.Sin(angle);
                verts[i * 2] = new Vector3(cos * innerR, 0f, sin * innerR);
                verts[i * 2 + 1] = new Vector3(cos * outerR, 0f, sin * outerR);
                norms[i * 2] = Vector3.up;
                norms[i * 2 + 1] = Vector3.up;
                var u = i / (float)segments;
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);

                var next = (i + 1) % segments;
                var triBase = i * 6;
                tris[triBase] = i * 2;
                tris[triBase + 1] = next * 2 + 1;
                tris[triBase + 2] = i * 2 + 1;
                tris[triBase + 3] = i * 2;
                tris[triBase + 4] = next * 2;
                tris[triBase + 5] = next * 2 + 1;
            }

            mesh = new Mesh { name = "SM_SpeedboatBeaconRing" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, BeaconRingMeshPath);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static void EnsureFolder(string parent, string folderName)
        {
            var full = $"{parent}/{folderName}";
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
