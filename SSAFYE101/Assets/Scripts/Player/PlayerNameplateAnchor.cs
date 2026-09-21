using Fusion;
using GetOut.Core;
using UnityEngine;

namespace GetOut.Player
{
    /// <summary>
    /// 아바타 머리 위에 네임태그가 붙을 지점을 UI 에 알린다.
    /// <b>Player 가 앵커를 대고, UI 가 그 위에 이름을 그린다.</b>
    ///
    /// <para>
    /// 소유자는 Network 가 스폰 때 정한 <c>InputAuthority</c> 다(<c>SpawnAsync</c> 4번째 인자).
    /// 여기서는 그 원값을 <see cref="PlayerNameplates"/> 레지스트리에 실어 넘길 뿐이다 —
    /// UI 는 그 레지스트리만 보고 Player·Fusion 을 모른다(<c>LocalPlayerHealth</c> 와 같은 브리지).
    /// </para>
    ///
    /// <para>
    /// <b>[Networked] 상태가 없다.</b> 소유자·본인여부는 Fusion 이 이미 아는 값이고,
    /// 위치는 <see cref="head"/> Transform 이 든다. 복제할 것이 없다.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerNameplateAnchor : NetworkBehaviour
    {
        [SerializeField]
        [Tooltip("네임태그가 붙을 머리 위 지점. 비우면 이 오브젝트의 transform 을 쓴다.")]
        private Transform head;

        public override void Spawned()
        {
            // ⚠️ InputAuthority.RawEncoded 다 — InputAuthority.PlayerId 가 아니다.
            // 후자는 0-based 라 한 칸 어긋난다(FusionLobbyBackend.ToPlayerId 주석,
            // Interaction 담당이 2026-09-01 에 실제로 밟음). RawEncoded 가 곧 PlayerId.Value.
            PlayerNameplates.Register(
                this,
                gameObject.scene.handle,
                Object.InputAuthority.RawEncoded,
                head != null ? head : transform,
                HasInputAuthority);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            // 나가거나 씬이 바뀌면 앵커가 사라진다 — UI 가 그 이름을 걷을 수 있게 알린다.
            PlayerNameplates.Unregister(this);
        }
    }
}
