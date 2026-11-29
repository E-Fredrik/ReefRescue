using System;

namespace ReefRescue.Player
{
    [Serializable]
    public class HelpBookCategory
    {
        public string name;
        public HelpBookEntry[] entries = Array.Empty<HelpBookEntry>();
    }
}
