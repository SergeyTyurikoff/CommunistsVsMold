using UnityEngine;

namespace Kommunisty.Games1
{
    public sealed partial class SlicePlayer
    {
        // Use the OS pointer. Gameplay aim is drawn independently by the stage.
        void ReleaseMenuCursor()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (Application.isFocused && !isolatedCheck) Cursor.visible = true;
#endif
        }
    }
}
