using UnityEngine;

namespace ReefRescue.Player
{
    public static class MapArt
    {
        const float BeachBackZ = -40f;
        const float ShoreZ = 1f;
        const float HeadlandX = 66f;
        const float LaneHalfWidth = 43f;
        const float TownHalfWidth = 124f;

        static readonly Color Shallow = new Color32(79, 195, 201, 255);
        static readonly Color Mid = new Color32(31, 122, 153, 255);
        static readonly Color Deep = new Color32(11, 60, 93, 255);
        static readonly Color Foam = new Color32(191, 241, 238, 255);
        static readonly Color Sand = new Color32(242, 216, 167, 255);
        static readonly Color SandShadow = new Color32(217, 183, 126, 255);
        static readonly Color Grass = new Color32(90, 190, 140, 255);
        static readonly Color GrassShadow = new Color32(52, 142, 112, 255);
        static readonly Color Ink = new Color32(18, 50, 63, 255);

        static float Noise(float x, float z, float scale) => Mathf.PerlinNoise(x * scale + 37.2f, z * scale + 91.7f);

        public static float CoastHalfWidth(float z) => HeadlandX + (Noise(0f, z, 0.035f) - 0.5f) * 16f;

        public static float ShoreLine(float x) => ShoreZ + (Noise(x, 0f, 0.08f) - 0.5f) * 3f;

        public static bool IsTown(float x, float z) =>
            z < BeachBackZ + (Noise(x, 0f, 0.1f) - 0.5f) * 3f && Mathf.Abs(x) < TownHalfWidth;

        public static bool IsWater(float x, float z) => z >= ShoreLine(x) && Mathf.Abs(x) < CoastHalfWidth(z);

        public static Color WaterColor(float z)
        {
            var garden = Color.Lerp(Shallow, Mid, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(81f, 119f, z)));
            return Color.Lerp(garden, Deep, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(171f, 206f, z)));
        }

        public static Color Terrain(float x, float z)
        {
            var grain = Noise(x, z, 0.45f) - 0.5f;
            var side = CoastHalfWidth(z) - Mathf.Abs(x);
            var shore = ShoreLine(x);
            if (IsTown(x, z))
                return Color.Lerp(GrassShadow, Grass, 0.65f + grain * 0.5f);
            if (side <= 0f)
            {
                if (side > -3.5f) return Color.Lerp(Sand, SandShadow, 0.35f + grain);
                var hill = Mathf.SmoothStep(0f, 1f, Noise(x, z, 0.028f) * 1.8f - 0.4f);
                var green = Color.Lerp(GrassShadow, Grass, hill + grain * 0.18f);
                return Color.Lerp(green, Ink, Mathf.InverseLerp(72f, 90f, Mathf.Abs(x)) * 0.25f);
            }
            if (z < shore)
            {
                var beach = Color.Lerp(Sand, SandShadow, Mathf.Max(0f, grain));
                return shore - z < 2.2f ? Color.Lerp(beach, SandShadow, 0.7f) : beach;
            }

            var water = WaterColor(z);
            var lane = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LaneHalfWidth - 18f, LaneHalfWidth + 6f, Mathf.Abs(x)));
            var floor = Mathf.Lerp(0.42f, 0.14f, Mathf.InverseLerp(40f, 215f, z));
            water = Color.Lerp(water, Sand, lane * (floor + (Noise(x, z, 0.09f) - 0.5f) * 0.22f));
            var ripple = Mathf.Sin(z * 0.55f + Noise(x, z, 0.06f) * 9f);
            if (ripple > 0.94f) water = Color.Lerp(water, Foam, 0.12f);
            var edge = Mathf.Min(z - shore, side);
            if (edge < 1.4f) return Color.Lerp(Color.white, Foam, edge / 1.4f);
            if (edge < 7f) water = Color.Lerp(water, Foam, (7f - edge) / 7f * 0.45f);
            return water;
        }
    }
}
