using UnityEngine;

namespace GetOut.Interaction.Network
{
    // Host 공유 장부의 합성 지점 — 모든 어댑터가 같은 장부 실물을 읽게 하는 한 곳.
    //
    // 장부(속박·좌석·돈보따리·인벤토리)는 순수 C# 객체고 경기당 하나여야 한다 —
    // 어댑터마다 따로 만들면 "가위를 든 사실"이 어댑터마다 달라진다. 씬에 이 컴포넌트를
    // 하나 두고 어댑터들이 참조한다. 상태 복제는 각 어댑터 몫(장부는 Host 메모리).
    //
    // 후속 티켓에서 함정·문·종료 판정 장부가 같은 자리에 추가된다.
    public sealed class InteractionLedgerContext : MonoBehaviour
    {
        // [테스트전용] 실값 미정 — 규칙 코드가 아니라 설정 공급 지점이라 인스펙터 기본값.
        [SerializeField] private float _maxInteractDistance = 3f;
        [SerializeField] private float _repickupBlockSeconds = 0.5f;
        [SerializeField] private int _generalSlots = 2;
        [SerializeField] private int _cableTieMaxStack = 4;
        [SerializeField] private float _carDepartureHoldSeconds = 2f;
        [SerializeField] private int _carSeatCount = 4;

        public RestraintLedger Restraints { get; private set; }
        public CarSeats CarSeats { get; private set; }
        public MoneyBagLedger MoneyBag { get; private set; }
        public EquipmentInventory Equipment { get; private set; }

        // 역할 공급자 — 부트스트랩이 로비 서비스를 감싼 LobbyRoleSource로 채운다.
        public IActorRoleSource RoleSource { get; set; }

        private void Awake()
        {
            Restraints = new RestraintLedger();
            CarSeats = new CarSeats(new CarEscapeSettings(_carDepartureHoldSeconds, _maxInteractDistance, _carSeatCount));
            MoneyBag = new MoneyBagLedger(Restraints, new MoneyBagSettings(_repickupBlockSeconds, _maxInteractDistance));
            Equipment = new EquipmentInventory(Restraints, MoneyBag, CarSeats,
                new EquipmentInventorySettings(_generalSlots, _repickupBlockSeconds, _maxInteractDistance, _cableTieMaxStack));
        }

        // [테스트전용] 공급자 미배선이면 도둑 통과값 — 기존 검증 씬(로비 없는 단독 실행)을
        // 살리는 폴백이고, 공급자가 채워지는 순간 실측(Unassigned 거부 포함)으로 바뀐다.
        public bool TryGetRole(int actorId, out PlayerRole role)
        {
            if (RoleSource != null)
            {
                return RoleSource.TryGetRole(actorId, out role);
            }
            role = PlayerRole.Thief;
            return true;
        }
    }
}
