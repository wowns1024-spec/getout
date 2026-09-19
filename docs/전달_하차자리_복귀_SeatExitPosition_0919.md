# 전달 — 하차하면 「탄 자리」로 되돌리기 (Player 한 줄)

작성: Interaction(J3) · 2026-09-19 · 기준 커밋 `fa7280011`(`test/integration-0906`)
받는 곳: Player(@J2) · Jira **S15P21E101-469** · 관련 **-429**(탑승 갈래) · **-468**(Interaction 쪽)

## 무엇이 문제인가

자동차에서 내리면 **좌석 자리에 그대로 선다** — 차 안에 박힌 채다.
사용자 요청(2026-09-19): "하차할 땐 E 눌렀던 위치에서 다시 내리게끔."

## Interaction 쪽은 끝났다

탑승을 **허가한 그 순간**의 아바타 자리를 배우의 복제 상태에 적고 Core 계약으로 낸다.

```csharp
// GetOut.Core / IInteractionStateQuery
Vector3 SeatExitPosition { get; }   // 차에 타려고 E 를 누른 그 자리(월드)
```

- 적는 곳은 **좌석 장부가 아니라 배우**(`InteractionInputRelay`)다. 좌석은 내리는 순간 비는데
  아바타를 옮기는 쪽은 **바로 그 틱**에 자리를 알아야 하기 때문이다.
- 적는 시점은 **탑승 허가 직후**(`NetworkCarAuthority.HostInteractPressed`) — 아바타가 아직 차 밖에
  서 있는 마지막 순간이다. 한 틱만 늦어도 좌석으로 옮겨져 자리를 잃는다.
- 한 번도 타지 않았으면 **지금 자리**를 답한다(`SeatPosition` 과 같은 규약) — 언제 읽어도 원점으로
  순간이동하지 않는다.

## 요청 — 한 줄

`PlayerMovementController.FixedUpdateNetwork` 의 「하차 전이」 블록(이미 CC 를 껐다 켜는 그 자리):

```csharp
if (wasSeated)
{
    controller.enabled = false;
    transform.position = interaction.SeatExitPosition;   // ← 이 줄
    controller.enabled = true;
    wasSeated = false;
}
```

좌석 자세와 **같은 분업**이다 — 자리는 Interaction 이 정하고 아바타를 옮기는 것은 Player 다
(`IInteractionStateQuery.IsSeated` 주석: "아바타 위치는 Player 컨트롤러가 매 틱 덮어쓰기 때문").
그래서 Interaction 에서 아바타를 옮기지 않고 값만 냈다.

## 참고

- 탑승 중 **돈보따리는 손에서 내려 그린다**(같은 날 요청, Interaction 쪽에서 처리 완료) — 앉은 자세가
  자루 없이 탈 때와 같아진다. 운반 자체는 그대로라 반출 판정에는 영향이 없다.
- 「자루를 들면 자동차 출발이 안 된다」는 **재현되지 않았다**(사용자 재시도에서 탈출 성공). 규칙 층에
  돈보따리가 출발을 막는 코드는 없다 — 실험판 시계(탈출 창 300~360초, 하네스가 340초에 되감음)와
  자루의 이동 25% 감속이 겹친 타이밍으로 본다.
