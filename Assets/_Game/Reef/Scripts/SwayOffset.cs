using UnityEngine;

namespace ReefRescue.Reef
{
    [RequireComponent(typeof(Animator))]
    public class SwayOffset : MonoBehaviour
    {
        [SerializeField] private Vector2 speedRange = new Vector2(0.85f, 1.15f);

        void Start()
        {
            var animator = GetComponent<Animator>();
            animator.speed = Random.Range(speedRange.x, speedRange.y);
            animator.Play(0, 0, Random.value);
        }
    }
}
