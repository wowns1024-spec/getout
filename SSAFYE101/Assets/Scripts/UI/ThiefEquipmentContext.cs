using GetOut.Core;
using GetOut.Network;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>같은 경기의 명부와 로컬 카메라 준비를 확인한다. 관전 불가를 생존으로 추정하지 않는다.</summary>
    public sealed class ThiefEquipmentContext
    {
        private readonly Scene _scene;
        public ThiefEquipmentContext(Scene scene) => _scene = scene;
        public bool IsReady()
        {
            var services = NetworkServices.Instance;
            if (services == null || !_scene.isLoaded || !services.IsMatchPhaseReady ||
                !services.TryGetCurrentMatchId(out var matchId) ||
                !services.TryGetParticipants(matchId, out var participants)) return false;
            var phase = services.CurrentMatchPhase;
            if (!services.TryGetCurrentMatchId(out var after) || after != matchId) return false;
            int count = 0;
            var role = FinalRole.Unassigned;
            foreach (var participant in participants)
                if (participant.IsSelf) { count++; role = participant.Role; }
            return CanPresent(phase, role, count, LocalAvatarCamera.IsReady(_scene.handle), InputFocus.IsUiFocused(_scene.handle));
        }
        /// <summary>
        /// 발견자 액터 ID(= <see cref="PlayerId"/>.Value, ActorIds 계약)를 표시 이름으로 옮긴다.
        /// 명부는 Network 계층에만 있어 발견 알림 소스가 이 함수를 주입받아 쓴다. 못 찾으면 빈 문자열 —
        /// 소스가 익명 문안으로 되돌아간다(로비를 지나지 않은 단독 검증에서 명부가 빌 수 있다).
        /// </summary>
        public string ResolveName(int actorId)
        {
            if (actorId == 0) return string.Empty;
            var services = NetworkServices.Instance;
            if (services == null) return string.Empty;
            foreach (var participant in services.MatchParticipants)
                if (participant.Id.Value == actorId) return participant.DisplayName;
            return string.Empty;
        }

        /// <summary>현재 경기 국면·남은 시간. 서비스가 없으면 미준비 — 재촉 안내는 시계 없이 뜨지 않는다.</summary>
        public MatchPhaseSnapshot Match()
        {
            var services = NetworkServices.Instance;
            return services == null || !_scene.isLoaded ? MatchPhaseSnapshot.NotReady : services.CurrentMatchSnapshot;
        }
        public static bool CanPresent(MatchPhase phase, FinalRole role, int selfCount, bool cameraReady, bool uiFocused) =>
            (phase == MatchPhase.Preparation || phase == MatchPhase.Intrusion || phase == MatchPhase.Escape) &&
            role == FinalRole.Thief && selfCount == 1 && cameraReady && !uiFocused;
    }
}
