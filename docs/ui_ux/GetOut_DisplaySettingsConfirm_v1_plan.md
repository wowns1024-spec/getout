# 화면 설정 변경 확인 Modal v1 제작 계획

- Story: S15P21E101-270 / Task: S15P21E101-271 (5점)
- 기준 커밋: a47db1567, 작업공간: C:/w271
- 2026-09-09 사용자 제작 범위 및 완성 시안 승인.
- 근거: UI_UX_TONE_AND_MANNER.md 8.15.

## 범위와 재사용

기존 02_Components 페이지에 Dialog / Confirmation v1 구조를 파생하고 Primary·Secondary Button 및 Progress Bar / Linear v1을 중첩 인스턴스로 재사용한다. 원본, 색상 토큰, 폰트 스타일, 기존 페이지를 변경하지 않는다.

가로/세로 버튼 배치 × 되돌리기/없음/유지 포커스 6개 Variant. 시간·문구는 인스턴스에서 조정하며 초마다 Variant를 만들지 않는다. 한국어·영어, 15초 시작·진행 중·만료 직전·일시정지, 좁은 폭을 검증한다.

## 확정 정책

- 확인 UI 실제 표시부터 15초. Application Focus 상실 시 숫자와 Bar 모두 정지.
- 변경 유지 Primary, 되돌리기 Secondary 및 초기 포커스.
- Enter는 현재 포커스만 실행. Esc·시간 만료·되돌리기는 동일 복구 경로.
- 숫자를 주 정보로 하고 Bar는 remaining / 15 비율로 감소한다. 긴급 점멸·흔들림 없음.
- 배경 설정 조작 차단, Modal 내부 포커스 유지. 복구 후 기존 Toast 재사용.

## 제외 및 검증 경계

Unity 해상도 전환·타이머·저장·실제 포커스 제어는 이번 Task에 포함하지 않는다. Figma 정적 QA는 런타임 통과 근거가 아니다. 전체 main 통합은 사용자 요청으로 보류한다. 설정 전체 화면과 기본값 복원 확인창은 다음 작업이다.

## 제작 결과 보충

6개 Variant와 한영 검토 인스턴스 12개를 제작했다. 8초(8/15)와 1초(1/15)의 정확한 정적 비율을 표시하기 위해 기존 Progress Core에서 비공개 검토용 Core 2개만 파생했다. 매초별 공개 Variant를 만들거나 원본 Progress 컴포넌트를 수정하지 않았다. 실제 구현은 연속적인 remaining / 15 값을 사용한다.

정적 QA와 완성 시안 승인 완료, 커밋·병합 대기. 상세 내용은 같은 폴더의 GetOut_DisplaySettingsConfirm_v1_spec.md와 GetOut_DisplaySettingsConfirm_v1_QA.md에 기록한다.
