using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.TrashBeach;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ReefRescue.Editor
{
    // Scene wiring for the audio settings tab (master / music / SFX volume) and HUD/menu links.
    public static class AudioSettingsBuilder
    {
        public static void ApplyInScene()
        {
            var hud = Object.FindAnyObjectByType<GameHud>(FindObjectsInactive.Include);
            var hudDoc = hud ? hud.GetComponent<UIDocument>() : null;
            if (hudDoc)
            {
                WireHiddenWhileOpen(Object.FindAnyObjectByType<ShopPanel>(FindObjectsInactive.Include), hudDoc);
                WireHiddenWhileOpen(Object.FindAnyObjectByType<StationPanel>(FindObjectsInactive.Include), hudDoc);
            }

            var swim = Object.FindAnyObjectByType<SwimController>(FindObjectsInactive.Include);
            var audioMgr = Object.FindAnyObjectByType<GameAudioManager>(FindObjectsInactive.Include);
            if (audioMgr && swim)
            {
                var soAudio = new SerializedObject(audioMgr);
                var swimProp = soAudio.FindProperty("swim");
                if (swimProp != null) swimProp.objectReferenceValue = swim;
                soAudio.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(audioMgr);
            }

            var menus = Object.FindAnyObjectByType<GameMenus>(FindObjectsInactive.Include);
            if (menus)
            {
                var trashLog = Object.FindAnyObjectByType<TrashLog>(FindObjectsInactive.Include);
                var trashLogPanel = Object.FindAnyObjectByType<TrashLogPanel>(FindObjectsInactive.Include);
                var soMenus = new SerializedObject(menus);
                if (swim) soMenus.FindProperty("swim").objectReferenceValue = swim;
                if (trashLog) soMenus.FindProperty("trashLog").objectReferenceValue = trashLog;
                if (trashLogPanel) soMenus.FindProperty("trashLogPanel").objectReferenceValue = trashLogPanel;
                soMenus.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(menus);
            }
        }

        static void WireHiddenWhileOpen(Component panel, UIDocument hudDoc)
        {
            if (!panel || !hudDoc) return;
            var so = new SerializedObject(panel);
            var prop = so.FindProperty("hiddenWhileOpen");
            if (prop == null) return;

            if (prop.arraySize == 0)
            {
                prop.arraySize = 1;
                prop.GetArrayElementAtIndex(0).objectReferenceValue = hudDoc;
            }
            else
            {
                var slot0 = prop.GetArrayElementAtIndex(0).objectReferenceValue;
                if (slot0 == null)
                {
                    prop.GetArrayElementAtIndex(0).objectReferenceValue = hudDoc;
                }
                else if (slot0 != hudDoc)
                {
                    var alreadyPresent = false;
                    for (var i = 1; i < prop.arraySize; i++)
                    {
                        if (prop.GetArrayElementAtIndex(i).objectReferenceValue == hudDoc)
                        {
                            alreadyPresent = true;
                            break;
                        }
                    }
                    if (!alreadyPresent)
                    {
                        prop.InsertArrayElementAtIndex(0);
                        prop.GetArrayElementAtIndex(0).objectReferenceValue = hudDoc;
                    }
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(panel);
        }
    }
}
