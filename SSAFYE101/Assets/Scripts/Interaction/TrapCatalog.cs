using System;
using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 종류 → 정의 조회. 함정을 늘리는 유일한 입구다.
    //
    // 설치 규칙이 정의를 직접 들고 있지 않고 이 카탈로그를 거치는 이유는, 어댑터·미리보기·
    // Host 재검증이 전부 같은 정의를 읽게 하기 위해서다 — "설치 미리보기와 Host의 최종
    // 검증은 동일한 함정별 허용 표면 판정 로직을 사용한다."
    public sealed class TrapCatalog
    {
        private readonly Dictionary<TrapKind, TrapDefinition> _definitions = new Dictionary<TrapKind, TrapDefinition>();

        public void Register(in TrapDefinition definition)
        {
            SettingsGuard.ThrowIfDefault(in definition, nameof(definition));
            if (_definitions.ContainsKey(definition.Kind))
            {
                throw new ArgumentException("이미 등록된 함정 종류다.", nameof(definition));
            }
            _definitions.Add(definition.Kind, definition);
        }

        public bool TryGet(TrapKind kind, out TrapDefinition definition)
        {
            return _definitions.TryGetValue(kind, out definition);
        }

        public TrapDefinition Get(TrapKind kind)
        {
            if (!_definitions.TryGetValue(kind, out TrapDefinition definition))
            {
                throw new KeyNotFoundException("카탈로그에 등록되지 않은 함정 종류다 — 정의 데이터 배선 오류.");
            }
            return definition;
        }
    }
}
