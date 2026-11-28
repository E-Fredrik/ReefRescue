using UnityEngine;

namespace ReefRescue.Reef
{
    public class CausticsFlipbook : MonoBehaviour
    {
        static readonly int FrameA = Shader.PropertyToID("_CausticsA");
        static readonly int FrameB = Shader.PropertyToID("_CausticsB");
        static readonly int Blend = Shader.PropertyToID("_CausticsBlend");

        [SerializeField] private Texture2D[] frames;
        [SerializeField] private float framesPerSecond = 8f;

        void Update() => Show(Time.time);

        public void Show(float time)
        {
            if (frames == null || frames.Length == 0) return;
            var (current, next, blend) = Frame(time * framesPerSecond, frames.Length);
            Shader.SetGlobalTexture(FrameA, frames[current]);
            Shader.SetGlobalTexture(FrameB, frames[next]);
            Shader.SetGlobalFloat(Blend, blend);
        }

        public static (int current, int next, float blend) Frame(float position, int count)
        {
            var wrapped = Mathf.Repeat(position, count);
            var current = Mathf.FloorToInt(wrapped) % count;
            return (current, (current + 1) % count, wrapped - Mathf.Floor(wrapped));
        }
    }
}
