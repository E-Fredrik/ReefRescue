using UnityEngine;

namespace ReefRescue.Story
{
    [CreateAssetMenu(fileName = "SO_DialogueLine", menuName = "Reef Rescue/Dialogue Line")]
    public class DialogueLine : ScriptableObject
    {
        public string speaker;
        public Texture2D portrait;
        [TextArea(2, 5)] public string text;
        public bool cutaway;
        public CutsceneShot cutawayShot;

        public static string FillRating(string template, float rating) =>
            string.IsNullOrEmpty(template) ? template : template.Replace("{rating}", Mathf.RoundToInt(rating).ToString());
    }
}
