using System;
using UnityEngine;

namespace ReefRescue.Player
{
    [Serializable]
    public class HelpBookEntry
    {
        public string title;
        [TextArea(3, 12)] public string body;
        public string keys;
    }
}
