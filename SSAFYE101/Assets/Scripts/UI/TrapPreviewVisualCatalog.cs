using System;
using GetOut.Interaction;
using UnityEngine;

namespace GetOut.UI
{
    /// <summary>실물 Prefab의 시각 메시·상대 변환만 보관한다. 게임 컴포넌트는 복제하지 않는다.</summary>
    public sealed class TrapPreviewVisualCatalog : ScriptableObject
    {
        [Serializable] public struct Part
        {
            public Mesh Mesh;
            public Vector3 Position, Scale;
            public Quaternion Rotation;
        }
        [Serializable] public struct Entry
        {
            public TrapKind Kind;
            public Part[] Parts;
            // 구 계약이 실제 발동 형상을 설명하는 종류만 표시한다.
            public bool ShowsDetectionSphere;
        }
        [SerializeField] private Entry[] _entries;
        public Entry[] Entries => _entries;
#if UNITY_EDITOR
        public void SetEntries(Entry[] entries) => _entries = entries;
#endif
    }
}
