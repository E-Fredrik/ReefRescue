using UnityEngine;

namespace ReefRescue.Creatures
{
    public readonly struct ZoneBounds
    {
        public readonly Vector3 Center;
        public readonly Quaternion Rotation;
        public readonly Vector3 HalfSize;
        public readonly float ShoreMargin;
        public readonly float EdgeMargin;
        public readonly float CeilingY;

        public ZoneBounds(Vector3 center, Quaternion rotation, Vector3 size, float shoreMargin, float edgeMargin, float surfaceY, float minDepthBelowSurface)
        {
            Center = center;
            Rotation = rotation;
            HalfSize = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) * 0.5f;
            ShoreMargin = Mathf.Clamp(shoreMargin, 0f, HalfSize.z * 1.8f);
            EdgeMargin = Mathf.Max(0.01f, edgeMargin);
            CeilingY = surfaceY - Mathf.Max(0f, minDepthBelowSurface);
        }

        public Vector3 LocalMin => new Vector3(-HalfSize.x, -HalfSize.y, -HalfSize.z + ShoreMargin);

        public Vector3 LocalMax => HalfSize;

        public Vector3 ShoreDirection => Rotation * Vector3.back;

        public Vector3 ToLocal(Vector3 world) => Quaternion.Inverse(Rotation) * (world - Center);

        public Vector3 ToWorld(Vector3 local) => Center + Rotation * local;

        public bool Contains(Vector3 world)
        {
            var local = ToLocal(world);
            var min = LocalMin;
            var max = LocalMax;
            const float tolerance = 1e-4f;
            return local.x >= min.x - tolerance && local.x <= max.x + tolerance
                && local.y >= min.y - tolerance && local.y <= max.y + tolerance
                && local.z >= min.z - tolerance && local.z <= max.z + tolerance
                && world.y <= CeilingY + tolerance;
        }

        public Vector3 ClampInside(Vector3 world)
        {
            var local = ToLocal(world);
            var min = LocalMin;
            var max = LocalMax;
            local = new Vector3(
                Mathf.Clamp(local.x, min.x, max.x),
                Mathf.Clamp(local.y, min.y, max.y),
                Mathf.Clamp(local.z, min.z, max.z));
            var clamped = ToWorld(local);
            if (clamped.y > CeilingY)
            {
                clamped.y = CeilingY;
            }
            return clamped;
        }

        public Vector3 SteerInside(Vector3 world)
        {
            var local = ToLocal(world);
            var min = LocalMin;
            var max = LocalMax;
            var push = new Vector3(
                AxisPush(local.x, min.x, max.x),
                AxisPush(local.y, min.y, max.y),
                AxisPush(local.z, min.z, max.z));
            var steer = Rotation * push;
            float softCeiling = CeilingY - EdgeMargin;
            if (world.y > softCeiling)
            {
                steer.y -= (world.y - softCeiling) / EdgeMargin;
            }
            return steer;
        }

        public Vector3 PointAt(float u, float v, float w)
        {
            var min = LocalMin;
            var max = LocalMax;
            var local = new Vector3(
                InnerLerp(min.x, max.x, u),
                InnerLerp(min.y, max.y, v),
                InnerLerp(min.z, max.z, w));
            var world = ToWorld(local);
            float safeCeiling = CeilingY - EdgeMargin;
            if (world.y > safeCeiling)
            {
                world.y = safeCeiling;
            }
            return ClampInside(world);
        }

        float AxisPush(float value, float min, float max)
        {
            float margin = Mathf.Min(EdgeMargin, (max - min) * 0.5f);
            if (margin <= 0f)
            {
                return 0f;
            }
            if (value < min + margin)
            {
                return (min + margin - value) / margin;
            }
            if (value > max - margin)
            {
                return -(value - (max - margin)) / margin;
            }
            return 0f;
        }

        float InnerLerp(float min, float max, float t)
        {
            float margin = Mathf.Min(EdgeMargin, (max - min) * 0.5f);
            return Mathf.Lerp(min + margin, max - margin, Mathf.Clamp01(t));
        }
    }
}
