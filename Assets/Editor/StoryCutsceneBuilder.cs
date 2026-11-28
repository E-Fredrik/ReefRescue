using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.Story;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ReefRescue.Editor
{
    // Scene wiring for the new-game intro cutscene and the Chapter 2 transition.
    public static class StoryCutsceneBuilder
    {
        public static void ApplyInScene()
        {
            var oldCutsceneGo = GameObject.Find("StoryCutsceneCamera");
            if (oldCutsceneGo) Object.DestroyImmediate(oldCutsceneGo);

            var cutsceneGo = new GameObject("StoryCutsceneCamera");
            var cam = cutsceneGo.AddComponent<Camera>();
            cam.fieldOfView = 56f;
            cam.farClipPlane = 900f;
            cam.depth = 14f;
            cam.enabled = false;

            var urp = cutsceneGo.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            urp.requiresDepthOption = CameraOverrideOption.On;

            var overlays = Object.FindFirstObjectByType<StoryOverlaysUi>(FindObjectsInactive.Include);
            var diverArms = Object.FindFirstObjectByType<DiverArms>(FindObjectsInactive.Include);

            var cutsceneCam = cutsceneGo.AddComponent<StoryCutsceneCamera>();
            var soCut = new SerializedObject(cutsceneCam);
            soCut.FindProperty("cutsceneCam").objectReferenceValue = cam;
            soCut.FindProperty("overlays").objectReferenceValue = overlays;
            soCut.FindProperty("diverArms").objectReferenceValue = diverArms;
            soCut.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(cutsceneGo);

            var heroCam = Object.FindFirstObjectByType<MainMenuHeroCamera>(FindObjectsInactive.Include);
            var storyManager = Object.FindFirstObjectByType<StoryManager>(FindObjectsInactive.Include);
            if (storyManager)
            {
                var soSm = new SerializedObject(storyManager);
                soSm.FindProperty("cutsceneCamera").objectReferenceValue = cutsceneCam;
                soSm.FindProperty("heroCamera").objectReferenceValue = heroCam;
                soSm.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(storyManager);
            }

            var chapterOne = Object.FindFirstObjectByType<ChapterOneStory>(FindObjectsInactive.Include);
            if (chapterOne)
            {
                var soCh1 = new SerializedObject(chapterOne);
                soCh1.FindProperty("storyManager").objectReferenceValue = storyManager;
                soCh1.FindProperty("heroCamera").objectReferenceValue = heroCam;
                soCh1.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(chapterOne);
            }

            var session = Object.FindFirstObjectByType<GameSessionController>(FindObjectsInactive.Include);
            if (session)
            {
                var soSes = new SerializedObject(session);
                soSes.FindProperty("storyManager").objectReferenceValue = storyManager;
                soSes.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(session);
            }
        }
    }
}
