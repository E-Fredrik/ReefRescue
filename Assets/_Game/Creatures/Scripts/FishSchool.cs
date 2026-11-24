using UnityEngine;

namespace ReefRescue.Creatures
{
    public class FishSchool : MonoBehaviour
    {
        [SerializeField] private FishMovementSettings settings;
        [SerializeField] private GameObject fishPrefab;
        [SerializeField] private int count = 6;
        [SerializeField] private float spawnRadius = 1.5f;
        [SerializeField] private int seed = 1;
        [SerializeField] private CreatureZone zone;

        Transform[] fish;
        Animator[] animators;
        Vector3[] positions;
        Vector3[] velocities;
        Vector3[] nextVelocities;
        float[] wanderSeeds;
        float clock;

        public int Count => fish == null ? 0 : fish.Length;

        public CreatureZone Zone => zone;

        public Vector3 PositionOf(int index) => positions[index];

        public Vector3 VelocityOf(int index) => velocities[index];

        void Awake()
        {
            if (zone == null)
            {
                zone = GetComponentInParent<CreatureZone>();
            }
        }

        void Start()
        {
            if (fish == null)
            {
                Populate();
            }
        }

        void Update()
        {
            Step(Time.deltaTime);
        }

        public void Populate()
        {
            if (zone == null)
            {
                zone = GetComponentInParent<CreatureZone>();
            }
            if (zone == null || fishPrefab == null || settings == null || count <= 0)
            {
                Debug.LogWarning($"{name}: a fish school needs a CreatureZone parent, a fish prefab, movement settings and a count above 0.", this);
                enabled = false;
                return;
            }

            var random = new System.Random(seed);
            var bounds = zone.Bounds;
            var centre = bounds.PointAt(Next(random), Next(random), Next(random));
            var heading = Quaternion.Euler(0f, Next(random) * 360f, 0f) * Vector3.forward;
            float cruise = Mathf.Lerp(settings.MinSpeed, settings.MaxSpeed, 0.5f);

            fish = new Transform[count];
            animators = new Animator[count];
            positions = new Vector3[count];
            velocities = new Vector3[count];
            nextVelocities = new Vector3[count];
            wanderSeeds = new float[count];

            for (int i = 0; i < count; i++)
            {
                var offset = new Vector3(Next(random) * 2f - 1f, (Next(random) * 2f - 1f) * 0.4f, Next(random) * 2f - 1f) * spawnRadius;
                positions[i] = bounds.ClampInside(centre + offset);
                var direction = Quaternion.Euler(0f, (Next(random) - 0.5f) * 40f, 0f) * heading;
                velocities[i] = direction * cruise;
                wanderSeeds[i] = Next(random) * 100f;
                var instance = Instantiate(fishPrefab, positions[i], Quaternion.LookRotation(direction), transform);
                instance.name = $"{fishPrefab.name}_{i:00}";
                fish[i] = instance.transform;
                animators[i] = instance.GetComponent<Animator>();
                StartAtRandomPoint(animators[i], Next(random));
            }
        }

        public void Step(float deltaTime)
        {
            if (fish == null || zone == null || settings == null || deltaTime <= 0f)
            {
                return;
            }

            clock += deltaTime;
            var bounds = zone.Bounds;
            var weights = settings.Weights;

            for (int i = 0; i < fish.Length; i++)
            {
                var acceleration = SchoolSteering.Flock(i, positions, velocities, weights)
                    + SchoolSteering.Wander(wanderSeeds[i], clock, settings.WanderFrequency) * settings.WanderWeight
                    + bounds.SteerInside(positions[i]) * settings.BoundaryWeight;
                acceleration = Vector3.ClampMagnitude(acceleration, settings.MaxAcceleration);
                var velocity = SchoolSteering.ClampSpeed(velocities[i] + acceleration * deltaTime, settings.MinSpeed, settings.MaxSpeed, velocities[i]);
                nextVelocities[i] = SchoolSteering.LimitPitch(velocity, settings.MaxPitchDegrees);
            }

            float turn = 1f - Mathf.Exp(-settings.TurnSmoothing * deltaTime);
            for (int i = 0; i < fish.Length; i++)
            {
                velocities[i] = nextVelocities[i];
                positions[i] = bounds.ClampInside(positions[i] + velocities[i] * deltaTime);
                var body = fish[i];
                body.position = positions[i];
                body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(velocities[i]), turn);
                if (animators[i] != null)
                {
                    float speed01 = Mathf.InverseLerp(settings.MinSpeed, settings.MaxSpeed, velocities[i].magnitude);
                    animators[i].speed = Mathf.Lerp(settings.AnimationSpeedAtMinSpeed, settings.AnimationSpeedAtMaxSpeed, speed01);
                }
            }
        }

        static void StartAtRandomPoint(Animator animator, float normalizedTime)
        {
            if (animator == null || animator.runtimeAnimatorController == null || !Application.isPlaying)
            {
                return;
            }
            animator.Update(0f);
            animator.Play(animator.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, normalizedTime);
        }

        static float Next(System.Random random) => (float)random.NextDouble();
    }
}
