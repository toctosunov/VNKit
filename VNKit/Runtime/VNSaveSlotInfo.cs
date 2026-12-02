using System;

namespace VNKit
{
    /// <summary>
    /// A save slot's metadata, for a slot-list UI to bind to directly without knowing about
    /// VNSaveData/JSON at all. hasSave is false (and everything else default) for an empty slot.
    /// </summary>
    public struct VNSaveSlotInfo
    {
        public int slot;
        public bool hasSave;
        public DateTime savedAt;
        public string nodeId;
    }
}
