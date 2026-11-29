using System;
using UnityEngine;

namespace ReefRescue.Player
{
    [Serializable]
    public struct HudTourStep
    {
        public string target;
        public string title;
        [TextArea] public string body;

        public HudTourStep(string target, string title, string body)
        {
            this.target = target;
            this.title = title;
            this.body = body;
        }
    }
}
