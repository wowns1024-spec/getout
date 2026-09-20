namespace GetOut.Core
{
    // 발사 뒤 <b>공중에 잠깐 매달리기</b> — 바운스 패드의 천장 박치기용(Interaction ↔ Player 계약, 2026-09-17).
    //
    // 바운스 패드에 맞은 도둑은 머리로 천장(위층 바닥 타일)을 뚫고 <b>머리만 위층에 내민 채 1초</b> 멈췄다가
    // 떨어진다(사용자 확정). 그 1초 동안 몸이 중력으로 미끄러져 내려오면 머리가 위층에 있는 그림이 안 나온다.
    // 그래서 Interaction 이 "지금부터 seconds 동안 수직으로 멈춰 있어라"를 Player 에 부탁한다.
    //
    // Player 쪽 의미: seconds 동안 수직 속도를 0 으로 두고 중력을 더하지 않는다(수평 이동은 행동 불가가 따로
    // 막는다). 시간이 지나면 평소 중력으로 돌아간다. Host 권위에서만 부른다. 이미 매달린 중이면 시간을 갱신한다.
    //
    // IDamageable 과 <b>같은 컴포넌트</b>가 구현한다 — Interaction 은 IDamageable 을 `as ILaunchHang` 으로 캐스팅해
    // 지원 여부를 안다. 구현이 없으면 천장 아래서 멈추는 옛 동작으로 물러난다(기능 감지, 계약 강제 아님).
    public interface ILaunchHang
    {
        void ApplyHang(float seconds);
    }
}
