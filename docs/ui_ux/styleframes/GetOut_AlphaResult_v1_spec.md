# GetOut Alpha Result v1 — 최소 결과 화면 승인본

- 작성일: 2026-09-07
- Task: S15P21E101-241 / Story: S15P21E101-239
- 상태: 사용자 디자인 승인 완료 (2026-09-07), MR 통합 대기. 구현·실측 완료가 아니다.
- 기준 커밋: `2edeb5a27e303948838d987d4025ac49ec9b84f2`
- 범위: Figma 시안, PNG, 한·영 문구 및 정적 QA. Unity 코드·Scene·Prefab·패키지 변경 없음.
- [Figma 검토 페이지](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=860-23)

## 1. 판단 근거

- `docs/GAME_RULES.md`의 MVP 승패와 결과 판정, 탈출 이후 처리, 파티 로비 복귀 규칙.
- `docs/UI_UX_STRATEGY.md` 8.11: 전체 경기 종료 후 최소 결과와 다음 행동을 먼저 표시한다.
- `docs/UI_UX_TONE_AND_MANNER.md` 5, 8.29: 승인 색·문자 체계와 공통 컴포넌트를 재사용한다.
- `docs/UI_ALPHA_RETURN_WORK_CHECKLIST.md` 순서 2: Host의 전원 복귀, 참가자의 기다림, 개인 나가기를 분리한다.
- `docs/ui_ux/GETOUT_INGAME_EXIT_CONFIRMATION_MAPPING_v1.md`: Host 여부와 역할은 독립적이며 확인창은 취소에 먼저 초점을 둔다. 결과 확정 뒤 보상 영향은 추측하지 않는다.

이전 Personal Result Waiting Card는 재사용하지 않는다. 개인 탈출이나 관전 대상 없음으로 결과 화면을 여는 방식도 사용하지 않는다.

## 2. 화면 구성

기준 크기는 1920×1080이다. 결과 패널은 1120×716, 위치는 (400, 180)이다. 좌우·상하 안쪽 여백은 기존 32px 토큰을 사용한다. 화면 하단의 개인 나가기는 패널 안의 전원 복귀와 공간적으로 분리한다.

| 순서 | 표시 내용 | 판단 경계 |
| --- | --- | --- |
| 1 | 전체 경기 종료, 집주인 승패와 반출·저지 이유 | Host가 전체 `Ended`를 확정한 뒤 공급된 결과를 표시한다. UI가 생존 인원이나 관전 목록으로 승패를 계산하지 않는다. |
| 2 | 내 역할 아이콘, 닉네임, 개인 결과 | Host와 집주인을 동일시하지 않는다. 개인 탈출과 개인 승리를 구분한다. |
| 3 | 같은 파티 복귀 행동 또는 Host 기다림 | Host만 전원 복귀 행동을 갖는다. 비-Host에게 비활성 복귀 버튼을 대신 보여주지 않는다. |
| 4 | 경기 나가기 | 개인의 세션 이탈 → 메인 메뉴. 전원 파티 복귀와 다른 행동이다. |

금액·저지 횟수·속박 통계 등 상세 결과는 후속 계약·화면 범위다. 이번 시안에는 빈 표, 임의 통계, `0원`, 미확정 보상 유지·몰수 문구를 넣지 않았다. 결과/명부 공급이 준비되지 않은 경우의 실제 표시 정책은 데이터 계약 확인 후 정하며, 현재 예시를 대체 데이터로 사용하지 않는다.

### 시안용 예시 데이터

모든 시안은 같은 배치 비교를 위한 예시다. 집주인은 돈보따리 반출로 패배했고, 표시 대상은 돈보따리 없이 탈출한 도둑이다. 따라서 전체 결과는 `집주인 패배`, 내 결과는 `탈출함`이다. 다른 도둑의 반출 성공과 양립할 수 있다. Host 시안도 도둑 역할로 구성하여 Host 권한과 플레이 역할의 독립성을 드러낸다.

- KO 닉네임: `야식먹고도망가는도둑`
- EN 닉네임: `MidnightSnackBanditWithALongName`
- 이 값들은 예시이며 실제 경기·계정·API 기본값이 아니다. Figma 페이지 상단에도 예시 데이터임을 표시했다.
- 실제 승리·체포·이탈·중단 등 결과는 확정된 공급값에 맞춰 별도 매핑한다. 본 시안의 패배·탈출 문구를 고정하지 않는다.

## 3. 공용 컴포넌트 재사용 내역

| 용도 | 기존 Figma 원본 | 적용 |
| --- | --- | --- |
| 결과 패널 표면 | `221:23` Panel / Base v1 | 원본 연결을 유지한 인스턴스. 예시 슬롯을 숨기고 화면 구성 영역을 별도로 겹쳐 배치했다. 원본 수정·분리 없음. |
| 전원 복귀 | `234:64` Button / Primary v1 / Default | 라벨 속성 변경, 392×56 |
| 개인 나가기 | `254:370` Button / Secondary v1 / Default | 라벨 속성 변경, 224×56 |
| 집주인 상징 | `333:1394` Role Badge / Emblem v1 | 기존 48px 인스턴스 2배 확대. 새 아이콘 제작 없음. |
| 내 도둑 역할 | `333:3534` Role Badge / Emblem v1 | 기존 48px 인스턴스 |
| 나가기 확인 | `289:875` Dialog / Confirmation v1 | Horizontal / Focus=Cancel, 제목·본문 및 내부 버튼 라벨 속성 변경 |

기존 Ink Navy / Warm Ivory와 Panel 의미 토큰, 역할 Amber / Teal, 공용 문자 스타일을 사용한다. 화면 제목은 Black Han Sans, 본문·행동은 Noto Sans KR이다. 직접 만든 새 공통 컴포넌트·새 토큰·새 폰트는 없다. 모달 배경은 기존 Dialog Backdrop 토큰과 승인된 60% 불투명도를 사용한다.

## 4. 한·영 문구

| 용도 | 한국어 | 영어 |
| --- | --- | --- |
| 전체 종료 | 전체 경기 종료 | MATCH ENDED |
| 경기 결과 예시 | 집주인 패배 | Homeowner defeated |
| 이유 예시 | 돈보따리가 반출되었습니다. | The money bag was taken out. |
| 개인 결과 제목 | 내 결과 | YOUR RESULT |
| 개인 결과 예시 | 탈출함 | Escaped |
| Host 복귀 제목 | 같은 파티로 한 판 더 | Another round with the same party |
| Host 복귀 설명 | 현재 방을 유지한 채 모두 함께 돌아갑니다. | Everyone returns together. The current room is kept. |
| Host 복귀 버튼 | 파티 로비로 돌아가기 | Return to party lobby |
| 참가자 기다림 | 방장의 파티 로비 복귀를 기다리고 있습니다. | Waiting for the host to return to the party lobby. |
| 참가자 설명 | 연결을 유지하면 같은 파티로 함께 돌아갑니다. | Stay connected to return together. |
| 개인 나가기 안내 | 경기를 나가면 파티를 떠나 메인 메뉴로 이동합니다. | Leaving the match takes you out of the party and to the main menu. |
| 나가기 버튼 | 경기 나가기 | Leave match |
| 확인창 제목 | 경기에서 나갈까요? | Leave the match? |
| Host 확인 본문 1 | 방장이 나가면 현재 세션이 종료됩니다. | If you leave as host, the current session will end. |
| 확인 본문 공통 | 파티를 떠나 메인 메뉴로 이동합니다. | You will leave the party and go to the main menu. |
| 안전 행동 | 취소 | Cancel |

Host 확인창은 영향 안내와 공통 본문을 함께 표시하고, 비-Host는 공통 본문만 표시한다. 이미 전체 경기가 종료된 화면이므로 경기 중 미확정 결과의 보상 손실 경고를 그대로 복사하지 않는다. 보상 보존도 약속하지 않는다.

## 5. 입력·전환 사양과 후속 의존성

- 결과 화면은 자동으로 닫히거나 행동을 자동 실행하지 않는다.
- Host의 권장 첫 초점은 전원 복귀이며 Tab으로 개인 나가기로 이동한다. 참가자는 나가기만 행동 가능하다. 기다림 문장은 버튼·로딩 카운트다운이 아니다.
- 나가기 확인창에서는 취소가 초기 초점이다. Tab/Shift+Tab은 모달 안에서 순환하고 Esc는 취소와 동일하게 닫는다. 배경 클릭으로 닫거나 실행하지 않는다. 닫힌 뒤에는 호출한 나가기 버튼으로 초점을 돌린다.
- 모달 진입 입력을 확정 입력으로 재사용하지 않는다. 배경의 복귀·나가기 버튼은 확인창이 열린 동안 입력을 받지 않는다.
- Figma 정적 초점 표현만 검토했다. 실제 키보드 동작·중복 요청 방지·모달 입력 차단·프로토타입 연결은 이번 산출물에 구현하지 않았다.
- 복귀 요청, 실행 가능 여부, 진행·거절·실패 및 완료 신호의 실제 계약을 확인한 뒤 연결한다. 버튼이 그려졌다는 사실은 현재 런타임에서 실행 가능하다는 뜻이 아니다.
- 파티 복귀에 세션 퇴장 신호를 사용하지 않는다. 단순 씬 로드 완료만으로 복귀 완료를 추론하지 않는다. 새 로비 준비와 구독 연결 후 파티 화면을 표시한다.
- 복귀 이후 세션·방 코드·Host·희망 역할 유지, 준비 초기화, 다음 경기 역할 재배정은 기존 승인 정책을 따른다. 구현과 2피어 검증은 별도다.
- 긴 닉네임은 사용자 입력이므로 구현 시 계약상 길이를 확인하고, 지원 폭을 넘는 경우 기존 UI의 닉네임 말줄임 정책을 적용한다. 시스템 상태·버튼 라벨은 글꼴 축소나 임의 말줄임으로 숨기지 않는다.
- 21:9 및 해상도 대응, Win 빌드 가독성은 후속 실행 QA다. 이번 16:9 정적 검토와 혼동하지 않는다.

## 6. 검토 산출물

| 시안 | Figma 노드 | 같은 폴더의 PNG |
| --- | --- | --- |
| Host KO | [860:24](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=860-24) | `GetOut_AlphaResult_Host_KO_v1.png` |
| 참가자 KO | [863:9272](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=863-9272) | `GetOut_AlphaResult_Participant_KO_v1.png` |
| Host EN | [863:9320](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=863-9320) | `GetOut_AlphaResult_Host_EN_v1.png` |
| 참가자 EN | [863:9371](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=863-9371) | `GetOut_AlphaResult_Participant_EN_v1.png` |
| Host 나가기 KO | [865:91](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=865-91) | `GetOut_AlphaResult_LeaveHost_KO_v1.png` |
| 참가자 나가기 KO | [865:157](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=865-157) | `GetOut_AlphaResult_LeaveParticipant_KO_v1.png` |
| Host 나가기 EN | [865:9458](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=865-9458) | `GetOut_AlphaResult_LeaveHost_EN_v1.png` |
| 참가자 나가기 EN | [865:9509](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=865-9509) | `GetOut_AlphaResult_LeaveParticipant_EN_v1.png` |

정적 검증 기록은 `GetOut_AlphaResult_v1_qa.md`를 참고한다. 문서·이미지가 `UX/UI/main`에 통합되고 디자인 범위 QA가 끝나기 전에는 S241을 완료 처리하지 않는다.

## 7. 승인 기록

- 2026-09-07 사용자: `승인할게`.
- 승인 대상: Host·비-Host 한영 결과 화면 4개, 나가기 확인창 4개, 기존 공용 컴포넌트 재사용과 복귀·나가기 구분.
- 추가 디자인 수정 요청 없음. 승인된 시각 산출물은 변경하지 않는다.
- 승인은 디자인 범위이며 실제 복귀 API 연결·키보드 입력·네트워크 실측 완료 또는 미확정 보상 정책의 확정을 뜻하지 않는다.
- 커밋·푸시·MR 생성·병합은 별도 요청 후 진행한다.
