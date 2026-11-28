using System;
using UnityEngine;

namespace ReefRescue.Story
{
    [Serializable]
    public struct CutsceneShot
    {
        public Vector3 startPos;
        public Vector3 endPos;
        public Vector3 startLook;
        public Vector3 endLook;
        public float duration;
        public string eyebrow;
        public string caption;
    }
}
