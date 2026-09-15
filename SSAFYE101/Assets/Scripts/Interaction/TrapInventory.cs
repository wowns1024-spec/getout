using System;
using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 함정 재고 장부 — 집주인이 지금 몇 개를 들고 있는가.
    //
    // "함정은 일반 장비 인벤토리 2칸과 돈보따리 슬롯을 사용하지 않는 별도 함정 슬롯에
    //  중첩 보관한다" — 그래서 EquipmentFlags(보유 비트)가 아니라 수량 장부다.
    // 함정은 소모품이고 회수로 되돌아오므로, 규칙이 "있다/없다"만 알아서는 이중 소모와
    // 한도 초과를 막을 수 없다.
    //
    // 소지 한도는 슬롯 전체 총량으로 센다 ("함정 소지 한도는 4개"). 여러 종류를 동시에
    // 들 때 슬롯을 어떻게 나누는지는 아직 확정된 규칙이 없다 — 종류가 늘어날 때 정한다.
    public sealed class TrapInventory
    {
        private readonly Dictionary<int, Dictionary<TrapKind, int>> _carried =
            new Dictionary<int, Dictionary<TrapKind, int>>();

        private readonly int _maxCarried;

        public TrapInventory(int maxCarried)
        {
            if (maxCarried <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCarried), "소지 한도는 1개 이상이어야 한다.");
            }
            _maxCarried = maxCarried;
        }

        public int TotalCount(int ownerId)
        {
            if (!_carried.TryGetValue(ownerId, out Dictionary<TrapKind, int> byKind))
            {
                return 0;
            }
            int total = 0;
            foreach (KeyValuePair<TrapKind, int> entry in byKind)
            {
                total += entry.Value;
            }
            return total;
        }

        public int CountOf(int ownerId, TrapKind kind)
        {
            if (!_carried.TryGetValue(ownerId, out Dictionary<TrapKind, int> byKind))
            {
                return 0;
            }
            return byKind.TryGetValue(kind, out int count) ? count : 0;
        }

        // 총 소지 한도. UI 휠이 "몇 개 중 몇 개"를 그리려면 필요하다.
        public int MaxCarried => _maxCarried;

        public bool IsFull(int ownerId) => TotalCount(ownerId) >= _maxCarried;

        // 획득·회수 반환의 유일한 입구. 한도에 도달했으면 거부한다 —
        // "자동 교환은 일반 장비 슬롯에만 적용"하므로 함정 슬롯은 가득 차면 그냥 못 받는다.
        public bool TryStore(int ownerId, TrapKind kind)
        {
            if (kind == TrapKind.None)
            {
                throw new ArgumentException("함정 종류가 지정되지 않았다.", nameof(kind));
            }
            if (IsFull(ownerId))
            {
                return false;
            }
            if (!_carried.TryGetValue(ownerId, out Dictionary<TrapKind, int> byKind))
            {
                byKind = new Dictionary<TrapKind, int>();
                _carried.Add(ownerId, byKind);
            }
            byKind[kind] = (byKind.TryGetValue(kind, out int count) ? count : 0) + 1;
            return true;
        }

        // 설치 완료가 확정된 순간에만 부른다. 재검증 실패·취소 경로에서는 부르지 않는다 —
        // "유효하지 않으면 설치를 취소하고 함정 수량을 소모하지 않는다."
        public bool TryConsume(int ownerId, TrapKind kind)
        {
            if (!_carried.TryGetValue(ownerId, out Dictionary<TrapKind, int> byKind)
                || !byKind.TryGetValue(kind, out int count)
                || count <= 0)
            {
                return false;
            }
            if (count == 1)
            {
                byKind.Remove(kind);
            }
            else
            {
                byKind[kind] = count - 1;
            }
            return true;
        }

        // "준비 시간에 집주인에게 레고 함정 4개를 지급한다" — 한도를 넘겨 지급하지 않고
        // 실제로 들어간 개수를 돌려준다.
        public int Grant(int ownerId, TrapKind kind, int count)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), "지급 수량은 음수일 수 없다.");
            }
            int stored = 0;
            for (int i = 0; i < count; i++)
            {
                if (!TryStore(ownerId, kind))
                {
                    break;
                }
                stored++;
            }
            return stored;
        }
    }
}
