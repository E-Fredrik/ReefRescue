using UnityEngine;

namespace ReefRescue.Story
{
    public class DialogueOnStart : MonoBehaviour
    {
        [SerializeField] DialogueBox box;
        [SerializeField] DialogueLine[] lines;

        void Start() => box.Play(lines);
    }
}
