using System;
using UnityEditor;
using UnityEngine;

namespace GetOut.UI.Editor
{
    /// <summary>
    /// 플레이어 아바타 프리팹에 <c>PlayerNameplateAnchor</c> 를 붙인다. <b>멱등하다</b> —
    /// 이미 붙어 있으면 건너뛴다. 붙이는 일은 한 번이지만, 프리팹이 새로 갈리거나 앵커가
    /// 빠졌을 때 다시 돌릴 수 있게 메뉴로 둔다(<c>GetOut/UI/Prepare Interaction Prompt Copy</c> 와 같은 결).
    ///
    /// <para>
    /// <b>왜 스크립트로 붙이나.</b> <c>PlayerNameplateAnchor</c> 는 <c>NetworkBehaviour</c> 라
    /// 런타임에 못 붙인다 — Fusion 이 스폰 전에 프리팹에서 <c>NetworkObject.NetworkedBehaviours</c>
    /// 로 구워 두기 때문이다. 프리팹을 손으로 고치면 그 목록·GUID 가 어긋나기 쉬워, 저장 시
    /// Fusion 베이커가 그 목록을 채우도록 <see cref="PrefabUtility"/> 로 붙이고 저장한다.
    /// </para>
    ///
    /// <para>
    /// <b>타입을 리플렉션으로 얻는다.</b> 이 에디터 어셈블리가 <c>GetOut.Player</c> 를 컴파일
    /// 참조하지 않게 하려는 것이다 — 붙이는 일 하나 때문에 어셈블리 의존을 늘리지 않는다.
    /// </para>
    /// </summary>
    public static class NameplateAvatarSetup
    {
        private const string PrefabPath = "Assets/Scripts/Player/Capsule.prefab";
        private const string AnchorTypeName = "GetOut.Player.PlayerNameplateAnchor, GetOut.Player";

        [MenuItem("GetOut/UI/Attach Nameplate Anchor To Avatar")]
        public static void Apply()
        {
            var anchorType = Type.GetType(AnchorTypeName);
            if (anchorType == null)
            {
                Debug.LogError($"{AnchorTypeName} 타입을 못 찾았습니다. GetOut.Player 가 컴파일됐는지 확인하세요.");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                if (root.GetComponent(anchorType) != null)
                {
                    Debug.Log($"PlayerNameplateAnchor 가 이미 {PrefabPath} 에 붙어 있습니다. 건너뜁니다.");
                    return;
                }

                root.AddComponent(anchorType);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out var saved);

                Debug.Log(saved
                    ? $"PlayerNameplateAnchor 를 {PrefabPath} 에 붙였습니다."
                    : $"⚠️ {PrefabPath} 저장에 실패했습니다.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
