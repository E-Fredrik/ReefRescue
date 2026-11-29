using System;
using UnityEngine;

namespace ReefRescue.Core
{
    [Serializable]
    public class SpilledTrashSave
    {
        public string typeName;
        public ZoneId zone;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public float zoneHealthTaken;
    }
}
