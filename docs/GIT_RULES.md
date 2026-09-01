# GetOut(S15P21E101) Git/GitLab 협업 규칙

이 문서는 GetOut 프로젝트의 Git/GitLab 협업 규칙을 정의한다. 코드 스타일, 네트워크 설계, 입력/Steam/저장, Scene 구성, 테스트 기준 같은 엔지니어링 규칙은 이 문서의 범위가 아니다. 게임 기획은 `GAME_RULES.md`, Jira 작업 규칙은 `JIRA_RULES.md`를 참고한다.

- 원격 저장소: `https://lab.ssafy.com/s15-metaverse-game-sub1/S15P21E101.git` (SSAFY GitLab)
- 코드 리뷰·병합에는 Pull Request가 아닌 **Merge Request(MR)** 용어를 사용한다.
- **Unity 프로젝트는 저장소 루트가 아니라 `SSAFYE101/` 하위 폴더에 중첩**되어 있다. `.gitignore`/`CODEOWNERS`의 경로 규칙도 `SSAFYE101/` 접두사 기준이다. 경로를 다룰 때 이 중첩을 항상 감안한다. 로컬 클론 위치는 각자 자유다.
- 이 문서의 규칙은 **모든 모듈과 담당자에게 동일하게 적용된다.** 특정 모듈에만 해당하는 내용은 그 모듈을 명시하고, 나머지는 `<Module>` 표기로 일반화한다.
- AI는 사용자의 명시적 요청 없이 브랜치 생성·전환, 커밋, push, MR 생성·병합을 하지 않는다.

---

## 0. 문서 관리

| 항목 | 내용 |
| --- | --- |
| 배포 방식 | **Git으로 공유하지 않는다.** 별도 채널로 파일을 전달하고 각자 로컬 파일을 교체한다. |
| 추적 상태 | 미추적(untracked). `main` 직접 수정 금지의 예외 파일(§6.5) |

- 문서를 갱신하면 개정 이력에 한 줄을 추가하고, 무엇이 바뀌었는지 요약과 함께 팀 채널에 배포한다.
- 개정일이 다른 문서를 들고 작업하면 규칙 충돌이 조용히 발생한다. 스크럼에서 개정일을 맞춘다.
- 이 문서를 추적 파일이나 팀 공유 저장소 문서로 전환하는 순간 일반 티켓·브랜치 규칙이 적용된다.

### 개정 이력

| 개정일 | 내용 |
| --- | --- |
| 2026-08-27 | Git 규칙 전면 개정 최초 배포 (`testmain`·통합 창구·평일 아침 승격 주기 도입, Git 규칙만 분리) |

---

## 1. 브랜치 구조

### 1.1 계층

```
main                                최종 통합 브랜치. 직접 수정·push 금지.
│
├── testmain                        통합 테스트 베이스. main을 merge로만 따라간다.
│   └── test/<주제>                 일회용 검증 브랜치. 병합하지 않는다.
│
└── <Module>/main                   모듈 안정화 브랜치 (MR로만 변경)
    └── <Module>/dev                모듈 장기 작업 브랜치 (MR로만 변경)
        └── <type>/S15P21E101-<Task>-<설명>    Task 기능 브랜치
```

**흐름은 상향 전용이다.** 변경은 기능 브랜치 → 모듈 `dev` → 모듈 `main` → 전체 `main` 방향으로 흐른다. 하향 반영은 §3.7의 조건에서만 발생한다.

### 1.2 모듈과 담당자

Jira 에픽 6건이 논리 모듈과 1:1로 대응한다. 이 대응이 커밋 태그와 담당 구분의 기준이다.

| 담당자 | 일상 작업 브랜치 | 안정화 브랜치 | 논리 모듈 | Jira 에픽 |
| --- | --- | --- | --- | --- |
| J1 | `Network/dev` | `Network/main` | Network | S15P21E101-1 |
| J2 | `Player/Sound/dev` | `Player/Sound/main` | Player, Sound | S15P21E101-2 |
| J3 | `Interaction/dev` | `Interaction/main` | Interaction | S15P21E101-3 |
| D | `Leveldesign/dev` | `Leveldesign/main` | Level | S15P21E101-4 |
| E | `UX/UI/dev` | `UX/UI/main` | UI | S15P21E101-5 |
| F | 전담 모듈 dev 없음 | 전담 모듈 main 없음 | QA·문서 (§6.3) | S15P21E101-6 |

- **커밋 태그는 다음 7개만 사용한다**: `[Network]` `[Player]` `[Sound]` `[Interaction]` `[Level]` `[UI]` `[QA]`. 브랜치명(`[Leveldesign]`, `[UX/UI]`, `[Player/Sound]` 등)을 태그로 쓰지 않는다.
- 전투(Combat) 작업은 별도 브랜치·에픽을 만들지 않는다. Jira 에픽 S15P21E101-2의 범위이며 `Player/Sound` 브랜치에서 다룬다.

### 1.3 역할

역할은 사람이 아니라 권한과 책임 단위로 정의한다. 한 사람이 여러 역할을 겸할 수 있다.

| 역할 | 정의 | 책임 |
| --- | --- | --- |
| 모듈 담당자 | 해당 모듈 `dev`/`main`의 소유자 | Task 작업, 승격 MR 생성, 자기 모듈 충돌 해결, 통합 MR 생성과 리허설 |
| 리뷰어 | MR 승인 권한자 | §3.6의 요건에 따라 승인 |
| 전체 `main` 병합 권한자 | 전체 `main`·`testmain`에 병합할 수 있는 사람 (GitLab Maintainer 역할) | 통합 창구 병합, 병합 직후 `main` → `testmain` 최신화 |

별도의 통합 전담 역할은 두지 않는다. 병합한 사람이 그 병합에 딸린 후속 작업까지 책임진다.

### 1.4 브랜치별 정의

| 브랜치 | 목적 | 최초 생성 기준 | 병합 대상 | 직접 push | 수명 |
| --- | --- | --- | --- | --- | --- |
| `main` | 최종 통합 | — | — | **금지** | 영구 |
| `testmain` | 통합 테스트 베이스 | `main` (§4.2) | **없음 (단방향)** | 전체 `main` 병합 권한자만, merge-forward 목적으로 | 영구 |
| `test/*` | 일회용 검증 | `testmain` | **없음 (폐기)** | 허용 | 검증 후 삭제 |
| `<Module>/main` | 모듈 안정화 | `main` (최초 1회) | `main` | **금지 (MR만)** | 영구 |
| `<Module>/dev` | 모듈 장기 작업 | `<Module>/main` | `<Module>/main` | **금지 (MR만)** | 영구 |
| 기능 브랜치 | Task 작업 | `<Module>/dev` | `<Module>/dev` | 허용 | 병합 후 삭제 |
| `fix/*` | 긴급 버그 | `<Module>/main` | `<Module>/main` | 허용 | 병합 후 삭제 |
| `sync/*` | 동기화 충돌 해결 | `<Module>/main` | `<Module>/main` | 허용 | 병합 후 삭제 |

- 모듈 `main`은 최초 1회만 전체 `main`에서 분기한다. 이후 전체 `main`을 정기적으로 끌어내리지 않는다.
- 모듈 `dev`는 병합 후에도 삭제하지 않는 장기 작업 브랜치로 유지한다.
- **기능 브랜치의 "병합 후 삭제"는 MR 병합 시 GitLab의 "소스 브랜치 삭제(Delete source branch)" 체크박스를 켜는 것으로 실행한다.** MR 작성자가 MR 생성 시점에 켜둔다.
- 원격에 담당 모듈 `dev` 브랜치가 아직 없으면 임의로 대체 브랜치에서 작업하지 말고 팀의 브랜치 준비를 기다린다.

> **모듈 브랜치가 전체 `main`에서 멀어져도 상향 병합 비용이 누적되지는 않는다.** Git의 병합 기준점(merge base)은 병합할 때마다 갱신되므로, 같은 모듈을 두 번째로 병합할 때는 직전 병합 이후의 변경만 대상이 된다. 같은 충돌을 다시 해결할 일은 없다.

### 1.5 Git 참조 이름 주의

Git은 같은 경로에 브랜치와 디렉터리를 동시에 둘 수 없다.

- `Player/Sound/main`과 `Player/Sound/dev`는 공존 가능하다.
- 그러나 `Player/Sound`라는 이름의 브랜치를 만들면 위 두 브랜치가 깨진다.
- **모듈 이름만으로 된 브랜치(`Player`, `Network`, `UX` 등)를 만들지 않는다.**

---

## 2. 명명 규칙

- 장기 작업 브랜치: `<Module>/dev`
- 안정화 브랜치: `<Module>/main`
- 기능 브랜치 (Task 작업용, `dev`에서 분기해 `dev`로 MR): `<type>/S15P21E101-<Task 번호>-<짧은-영문-설명>`
- 긴급 버그 임시 브랜치: `fix/S15P21E101-<Task 번호>-<짧은-영문-설명>`
- 충돌 해결용 임시 동기화 브랜치: `sync/S15P21E101-<Task 번호>-<모듈>-main`
- F의 임시 브랜치: 동일한 기능 브랜치 명명을 쓰되 base가 전체 `main`이다 (§6.3)
- 일회용 검증 브랜치: `test/<짧은-영문-주제>`
- 커밋: `[S15P21E101-<Task 번호>] <type>: [모듈] 작업 내용`
- 커밋 예: `[S15P21E101-42] feat: [Player] 1인칭 이동 구현`
- **MR 제목에는 대표 Task 번호를 표시**하고, 본문에는 포함된 모든 Task 번호를 적는다. 대표 Task는 그 MR에서 가장 핵심이 되는 Task 하나를 고른다.
- `전체 main → 모듈 main` 동기화 MR 제목: `[Sync][모듈] 전체 main 동기화`
- 허용 type: `feat`, `fix`, `docs`, `design`, `refactor`, `chore`, `test`
- 커밋의 `[모듈]` 태그는 §1.2의 고정 7개만 사용한다.

`test/*`는 Task 번호를 붙이지 않는 예외다. 병합되지 않고 폐기되므로 브랜치 자체의 추적성이 필요하지 않다. 대신 검증 결과는 Jira에 코멘트로 남긴다(§4.4).

---

## 3. 작업 흐름

### 3.1 Task 작업 — 기능 브랜치 → 모듈 `dev`

- 각 담당자는 Task마다 자신의 모듈 `dev`에서 기능 브랜치를 분기해 작업한다. 작업이 끝나면 그 기능 브랜치에서 같은 모듈 `dev`로 MR을 보낸다. **모듈 `dev`에 직접 push하지 않는다.**
- 기능 브랜치 → 모듈 `dev` MR은 작성자 본인이 승인·병합해도 된다 (실질 리뷰 게이트 아님).
- 모든 커밋에는 작업한 Jira Task 번호를 포함한다.
- 기능 브랜치는 본인만 사용하는 동안에는 rebase로 정리해도 된다. 다른 사람이 그 브랜치를 참조하기 시작하면 merge만 사용한다.

### 3.2 승격 — 모듈 `dev` → 모듈 `main`

#### 승격 주기

**평일 아침마다, 지난 승격 이후 모듈 `dev`에 새로 병합된 내용이 있으면 승격 MR을 생성한다.**

- 이 주기는 모든 모듈에 동일하게 적용한다.
- 새로 병합된 내용이 없는 날은 승격하지 않는다. 빈 MR을 만들지 않는다.
- Green Gate를 통과하지 못한 날은 승격을 보류하고 **스크럼에서 사유를 공유한다.** 조용히 건너뛰지 않는다.
- **월/목에는 통합 창구가 열리기 전에 승격을 마친다.** 창구 이후의 승격분은 다음 창구 대상이다.
- 아침 승격 마감 시각은 통합 창구 시각과 함께 정한다 (부록 C-1).

#### 아침 주기를 기다리지 않는 승격

아래는 즉시 승격할 수 있다. 사유를 MR 본문에 적는다.

- 다른 모듈이 그 변경을 기다리고 있다 (§5.3 계약 변경 포함)
- 긴급 버그 수정이 포함되어 있다 (§6.1)

#### 미완성 기능 방지

매일 승격하면 기능이 절반만 완성된 상태로 모듈 `main`에 올라갈 수 있다. 이를 막는 것은 승격 주기가 아니라 아래 두 가지다.

- 미완성 기능은 **비활성 상태로 병합**한다. 진입점을 연결하지 않거나 설정으로 꺼둔다.
- 승격 MR 본문에 "포함된 미완성 기능과 비활성화 방식"을 적는다. 없으면 "없음"으로 적는다.

#### MR 요건

- 제목에 대표 Task 번호, 본문에 포함된 모든 Task 번호를 기록한다.
- **작성자 외 다른 팀원 한 명 이상의 리뷰와 승인**을 받은 뒤 병합한다. 아침 승격 MR의 리뷰도 같은 날 오전 안에 처리하는 것을 원칙으로 한다.
- 모듈 `main`은 안정화 브랜치이므로 **직접 push하지 않고 MR을 통해서만 변경한다.** 긴급 버그도 임시 fix 브랜치에서 MR로 반영하며 직접 push 예외를 허용하지 않는다.

#### Green Gate — 승격 MR 생성 전 통과 조건

하나라도 실패하면 MR을 올리지 않는다. 각 항목의 구체적 검증 방법은 팀의 테스트 기준을 따른다.

- [ ] 컴파일 에러 0건
- [ ] 자동 테스트 통과, 자동화가 없는 영역은 재현 가능한 수동 검증 완료
- [ ] 에디터 콘솔에 신규 에러/예외 없음 (기존 알려진 warning은 예외)
- [ ] 기존 테스트를 깨뜨리지 않음
- [ ] 미완성 기능이 켜진 상태로 들어가지 않음
- [ ] 공동 파일(§5.1)을 무단 수정하지 않았다
- [ ] 다른 모듈이 참조하는 계약을 변경했는지 확인했다 (§5.3)
- [ ] 다른 담당자의 등록이 필요한 변경인지 확인했다 (§5.4)

검증을 실행할 수 없는 경우 사유와 위험을 보고하고 팀의 명시적 승인을 받기 전까지 병합을 보류한다. CI가 도입되면 컴파일·자동 테스트 항목은 CI 결과로 대체한다.

### 3.3 통합 — 모듈 `main` → 전체 `main`

모듈 승격과 모듈 QA가 끝나면 해당 모듈 `main`에서 전체 `main`으로 통합 MR을 생성한다.

- **MR 생성은 상시. 병합은 월/목 통합 창구에서만 한다.** 창구 시각은 부록 C-1 참조.
- 다른 팀원 한 명 이상의 리뷰를 받아야 한다.
- 리허설 없이 통합하지 않는다. `testmain`이 없으면 §4.2의 생성이 먼저다.

#### ① 리허설 — 통합 MR 작성자의 의무

전체 `main`을 건드리기 전에, 일회용 브랜치에서 통합 결과를 먼저 확인한다.

```bash
git fetch origin

# testmain이 main과 같은 상태인지 확인 (0이 나와야 한다)
git rev-list --count origin/testmain..origin/main

git checkout -b test/integration-$(date +%Y%m%d) origin/testmain
git merge origin/<Module>/main        # 이번 창구에서 병합 예정인 모듈을 모두 병합
```

- 컴파일 + 자동 테스트 + 필요한 수동 검증을 실행한다.
- **리허설이 실패하면 전체 `main`을 건드리지 않는다.** 원인을 해당 담당자에게 알리고, 수정 후 새 브랜치에서 다시 실행한다.
- 리허설 결과(병합한 브랜치, 커밋 해시, 검증 결과)를 통합 MR 본문에 첨부한다.
- 리허설 브랜치는 성공·실패와 무관하게 병합하지 않고 삭제한다.

전체 `main`을 정기적으로 하향 동기화하지 않는 구조에서 **통합 문제를 사전에 잡아내는 지점은 이 리허설뿐이다.** 생략하면 문제가 전체 `main`에서 처음 드러난다.

#### ② 병합 순서

- 같은 창구에 여러 모듈의 통합 MR이 있으면 **의존성이 낮은 모듈부터** 병합한다. 순서는 그 시점의 모듈 간 의존 관계를 보고 스크럼에서 정한다.
- 병합 순서를 팀 채널에 공지하고, 앞선 병합이 끝날 때까지 다음 병합을 대기한다.
- **앞선 병합으로 전체 `main`이 바뀌면 뒤따르는 MR은 리허설을 다시 실행한다.** 첫 리허설 결과는 무효다.

#### ③ 병합 후

- 병합한 사람이 곧바로 `main` → `testmain` merge를 수행한다 (§3.4).
- 결과를 팀 채널에 공지한다. 전체 `main` 최종 커밋 해시, 병합된 Task, 리허설에서 발견된 이슈와 생성한 티켓 번호를 포함한다.
- §3.7의 조건에 해당하는 변경이 들어갔으면 전 모듈에 동기화가 필요함을 함께 공지한다.

#### ④ 창구 외 병합

- 창구 사이에 완료된 승격분은 다음 창구까지 대기한다.
- 창구를 기다릴 수 없는 결함은 §6.1의 모듈 `fix/*` 경로로 처리한다. 이 경로는 전체 `main`을 거치지 않는다.

### 3.4 `testmain` 최신화

**`testmain`은 전체 `main`을 merge로만 따라간다. reset이나 강제 push를 사용하지 않는다.**

```bash
git checkout main && git pull origin main
git checkout testmain && git pull origin testmain
git merge main
git push origin testmain
```

- `testmain` 직접 push 권한은 전체 `main` 병합 권한자에게만 부여한다. 전체 `main`에 병합한 사람이 그 직후에 merge-forward를 수행한다.
- 이 목적 외의 변경을 `testmain`에 하지 않는다. 여기서 개발하지 않는다.
- **리허설과 검증을 `testmain`에서 직접 하지 않는다.** 반드시 `test/*` 일회용 브랜치를 파서 한다. `testmain`에 후보 모듈을 직접 병합하면, 나중에 반환·폐기된 코드가 `testmain`에 남아 전체 `main`에 영원히 없을 코드로 "통과" 신호를 만든다.
- 병합 권한이 없는 사람이 `testmain` 최신화가 필요하면 권한자에게 요청한다. `test/*` 브랜치를 파는 것은 권한과 무관하게 누구나 할 수 있다.

### 3.5 병합 방식과 이력 정책

| 대상 | 방식 |
| --- | --- |
| 기능 브랜치 → 모듈 `dev` | merge commit |
| 모듈 `dev` → 모듈 `main` | merge commit |
| 모듈 `main` → 전체 `main` | merge commit |
| `main` → `testmain` | merge commit |

- **squash와 rebase 병합을 사용하지 않는다.** merge commit 방식으로 병합해 Task별 커밋 이력을 유지한다.
- 여러 사람이 공유하는 장기 브랜치의 이력을 다시 쓰는 rebase와 강제 push는 사용하지 않는다.
- 공유 브랜치에서 reset, rebase, 강제 push로 이미 공개된 이력을 제거하지 않는다.
- 예외는 `test/*` 일회용 브랜치뿐이다. 병합되지 않고 폐기되므로 자유롭게 다뤄도 된다.

### 3.6 MR 리뷰 요건

| MR | 리뷰어 |
| --- | --- |
| 기능 브랜치 → 모듈 `dev` | 작성자 본인 승인 가능 (실질 리뷰 게이트 아님) |
| 모듈 `dev` → 모듈 `main` | 타인 1명 이상 |
| 모듈 `main` → 전체 `main` | 타인 1명 이상 + 리허설 결과 첨부 |
| `fix/*` → 모듈 `main` | 타인 1명 이상 |
| `[Sync][모듈]` 동기화 MR | 해당 모듈 담당자 + 타인 1명 |

- **리뷰어는 §1.2 담당자 표를 기준으로 수동 지정한다.** `CODEOWNERS`에 의한 자동 지정은 정비(부록 D-2)가 끝난 뒤 전환한다.
- 필수 자동 테스트, 빌드 또는 합의된 수동 검증이 실패했거나 실행되지 않은 MR은 병합하지 않는다.
- 충돌 해결 책임은 MR 작성자에게 있다.

### 3.7 전체 `main` → 모듈 `main` 동기화

정기적으로 하지 않는다. 아래 조건에 해당할 때만 수행한다.

| 조건 | 예 |
| --- | --- |
| 프로젝트 전체 설정이 전체 `main`에 반영됐다 | `SSAFYE101/ProjectSettings/`, `SSAFYE101/Packages/manifest.json`, `NetworkProjectConfig.fusion`, 어셈블리 구조 |
| 다른 모듈이 참조해야 하는 계약이 전체 `main`에 반영됐다 | 공용 타입·인터페이스 변경 (§5.3) |
| 전체 `main`에 긴급 수정이 반영됐다 | — |
| 통합 창구에서 같은 충돌이 반복된다 | — |

- 반영은 `[Sync][모듈] 전체 main 동기화` MR로 한다. **모듈 `main`에 직접 push해 동기화하지 않는다.**
- MR 본문에는 동기화 목적, 반영되는 변경, 관련 Task·MR 번호를 기록해 Jira 추적성을 유지한다.
- 모듈 `main` 동기화가 끝나면 최신 모듈 `main`을 같은 모듈 `dev`에 merge하고 검증한 뒤 MR로 반영한다.
- **진행 중인 Task에 전체 `main`을 임의로 동기화해 작업 범위를 바꾸지 않는다.** 위 조건이 아니면 동기화하지 않는다. 반드시 필요한 의존성이 생기면 관련 Jira 범위와 위험을 먼저 확인하고 `전체 main → 모듈 main → 모듈 dev` 순서로 반영한다.
- `[Sync]` MR에 충돌이 발생하면 해당 모듈 담당자는 모듈 `main`에서 `sync/S15P21E101-<Task>-<모듈>-main` 임시 브랜치를 분기해 전체 `main`을 merge하고 충돌을 해결한다. 충돌 해결용 `[Chore]` Task를 준비하고 검증 후 임시 sync 브랜치에서 모듈 `main`으로 MR을 보낸다. 전체 `main`이나 모듈 `main`에 직접 충돌 해결 커밋을 push하지 않는다.

---

## 4. 통합 테스트 라인 (`testmain` / `test/*`)

### 4.1 기본 원칙

1. `testmain`에서 직접 개발하지 않는다.
2. **`testmain`과 `test/*`에서 전체 `main`이나 모듈 브랜치로 병합하는 것은 금지한다.** 흐름은 단방향이다.
3. 발견한 문제는 **해당 모듈의 기능 브랜치에서 수정**하고, 모듈 `dev` → 모듈 `main` → 전체 `main` 정규 경로로 환류한다. `test/*`에서 고친 코드를 그대로 올리지 않는다.
4. `test/*` 브랜치는 결과를 Jira에 기록한 뒤 삭제한다.
5. `test/*`는 병합되지 않으므로 rebase·강제 push·삭제를 자유롭게 해도 된다. §3.5 이력 정책의 유일한 예외다.

### 4.2 `testmain` 최초 생성

원격에 `testmain`이 없으면 전체 `main` 병합 권한자가 아래로 생성한다.

```bash
git fetch origin && git checkout main && git pull origin main
git checkout -b testmain
git push -u origin testmain
```

생성 직후 GitLab 보호 설정: **push는 Maintainer 역할만, force push 금지.**

### 4.3 검증 브랜치를 쓰는 경우

`test/*`는 모든 담당자가 쓸 수 있다. **단일 모듈·단일 실행 환경에서는 드러나지 않는 문제**를 확인할 때 사용한다.

- 두 개 이상의 모듈이 함께 관여하는 동작
- 단일 실행에서는 드러나지 않는 동작 (다중 피어, Host/Client 역할 분리)
- 프로젝트 설정·패키지 설정·어셈블리 구성에 의존하는 동작
- 모듈 간 계약을 변경한 직후 (§5.3) — 창구를 기다리지 않고 바로 확인한다
- 다른 담당자의 등록이 필요한 변경을 반영한 직후 (§5.4)

```bash
git checkout testmain && git pull origin testmain
git checkout -b test/<주제>
git merge origin/<Module>/main origin/<Other>/main
# 검증 실행
git checkout main && git branch -D test/<주제>
```

### 4.4 결과 기록

브랜치를 삭제하기 전에 Jira에 다음을 남긴다.

1. 검증 목적
2. 병합한 브랜치와 커밋 해시
3. 재현 절차
4. 결과: 통과 / 실패 항목
5. 실패 시 생성한 수정 티켓 번호

---

## 5. 모듈 경계와 소유권

모듈 브랜치가 전체 `main`에서 멀어져도 상향 병합이 대체로 깨끗한 이유는 Git이 파일 단위로 병합하기 때문이다. 서로 다른 디렉터리만 건드리는 브랜치는 얼마나 떨어져 있어도 충돌하지 않는다.

이 전제가 깨지는 경우가 아래 세 가지다. 모든 모듈에 동일하게 적용된다.

### 5.1 공동 파일

여러 모듈이 함께 쓰는 파일은 모듈마다 다른 방향으로 수정되면 통합에서 반드시 충돌한다.

**규칙**

1. 공동 파일 변경은 **별도 Task로 분리**한다. 기능 Task에 끼워 넣지 않는다.
2. 소유자가 지정된 파일은 **소유자만 수정**한다. 다른 담당자는 소유자에게 변경을 요청한다.
3. 소유자가 없는 파일은 **변경 전에 팀 채널에 알리고** 동시 수정이 없음을 확인한 뒤 진행한다.
4. 공동 파일 변경이 전체 `main`에 병합되면 §3.7 조건에 해당하므로 각 모듈이 `[Sync]` MR로 반영한다.

**공동 파일 목록**

| 파일 | 소유자 |
| --- | --- |
| `SSAFYE101/Assets/Photon/Fusion/Resources/NetworkProjectConfig.fusion` | **Network 담당** |
| `SSAFYE101/ProjectSettings/*` | 지정 없음 → 팀 채널 사전 공지 |
| `SSAFYE101/Packages/manifest.json` | 지정 없음 → 팀 채널 사전 공지. 패키지·SDK의 추가/변경/제거는 별도 Jira 도입 티켓과 사용자 승인이 선행되어야 한다 |
| `SSAFYE101/Assets/Scenes/SampleScene.unity` (마스터 Scene) | **Level 담당** |
| `SSAFYE101/Assets/Scripts.meta` 등 공용 `.meta` | 지정 없음 |
| `.gitignore`, `.gitattributes`, `CODEOWNERS` (저장소 루트) | 지정 없음 → 팀 채널 사전 공지 |
| `GetOut.Core` 공용 타입 (`SSAFYE101/Assets/Scripts/Core/`) | 지정 없음, §5.3 대상 |

### 5.2 저장소 중첩 구조 주의

Unity 프로젝트가 `SSAFYE101/` 하위에 있으므로 경로를 혼동하지 않는다.

| 위치 | 예 |
| --- | --- |
| 저장소 루트 | `CODEOWNERS`, `.gitattributes`, `docs/` |
| Unity 프로젝트 루트 | `SSAFYE101/Assets/`, `SSAFYE101/ProjectSettings/`, `SSAFYE101/Packages/` |

`.gitignore`와 `CODEOWNERS` 경로 규칙을 추가할 때 `SSAFYE101/` 접두사를 반드시 확인한다. `.gitignore`의 제외 규칙(`Library/`, `Temp/`, `Logs/`, `Build/` 등)은 루트 기준과 `SSAFYE101/` 기준 양쪽에 유지한다.

### 5.3 모듈 간 계약 변경

다른 모듈이 참조하는 타입·인터페이스·메서드 시그니처를 변경하면, **Git 병합은 깨끗하게 끝나고 컴파일만 깨진다.** 텍스트 충돌이 없으므로 병합 시점에는 아무 경고도 나오지 않는다.

**규칙**

1. 변경 전에 스크럼 또는 팀 채널에 공유한다.
2. 영향받는 모듈 담당자를 승격 MR 리뷰어로 지정한다.
3. 승격 후 통합 창구를 기다리지 않고 `test/*` 검증을 실행한다(§4.3).
4. 통합 MR 본문에 "계약 변경 포함"과 영향 모듈을 명시한다.
5. 전체 `main` 병합 후에는 §3.7 조건에 해당하므로 영향받는 모듈이 `[Sync]` MR로 반영한다.

### 5.4 다른 담당자의 등록이 필요한 변경

내 모듈에서 무언가를 추가했는데, 그것이 **다른 곳의 설정 파일에 등록되어야 비로소 동작하는** 경우가 있다. 등록이 누락되면 **컴파일과 실행은 정상인데 기능만 조용히 동작하지 않는다.** 컴파일 에러도, 런타임 예외도, 경고도 발생하지 않으므로 원인 파악에 며칠이 걸릴 수 있다.

**규칙**

1. 추가 작업을 **시작하기 직전에** 필요한 등록이 있는지 확인한다.
2. 등록 대상에 소유자가 있으면 **소유자에게 먼저 통보**하고, 소유자가 등록을 반영한 것을 확인한 뒤 작업을 진행한다. 소유자가 없으면 §5.1 3항(팀 채널 공지)을 따르고 스스로 등록한다.
3. 등록 여부는 `test/*` 검증으로 실제 동작을 확인한다. 코드만 보고 판단하지 않는다.
4. 등록이 필요한 변경을 미리 해두지 않는다. 필요한 시점에 맞춰 통보하고 진행한다.

**등록이 필요한 변경 목록**

| 내 쪽 변경 | 등록이 필요한 곳 | 등록 소유자 |
| --- | --- | --- |
| 어셈블리 참조 추가 (`.asmdef`) | `NetworkProjectConfig.fusion`의 `AssembliesToWeave` 목록 | **Network 담당** |
| 새 Scene 추가 | `SSAFYE101/ProjectSettings/EditorBuildSettings.asset`의 Scene 목록 | 지정 없음 (부록 C-3) |
| 새 입력 Action | `SSAFYE101/Assets/InputSystem_Actions.inputactions` — `EditorBuildSettings.asset`의 `m_configObjects`로 프로젝트 전역 등록됨. **입력 Action 추가는 소유자 없는 파일 2개를 동시에 건드린다** | 지정 없음 (부록 C-3) |

이 목록에 없는 등록 관계를 발견하면 이 표에 추가하고 문서를 재배포한다.

### 5.5 Scene / Prefab 동시 편집 방지

- Scene, Prefab 파일은 병합 충돌 해결이 사실상 불가능하다. (`unityyamlmerge` 미도입 — 부록 C-2)
- 편집 전 스크럼 또는 팀 채널에서 **작업 선언(lock)** 을 한다.
- 마스터 Scene은 소유자(Level 담당)만 수정한다. 다른 담당자는 각자의 테스트 Scene에서 검증한 뒤 **Prefab 단위로 통합을 요청**한다.
- 가능하면 Prefab Variant, Prefab 분리, 설정 에셋 분리로 파일 접점을 줄인다.

### 5.6 Git 관련 리포지토리 설정

아래 설정을 유지한다. 변경은 §5.1 공동 파일 절차를 따른다.

- Unity Editor: **Asset Serialization = Force Text**, **Version Control = Visible Meta Files** — Unity 파일이 Git에서 diff·병합 가능하려면 필수다.
- Git LFS: 이미지·오디오·모델 등 대용량 바이너리 에셋은 `.gitattributes`의 LFS 패턴으로 추적한다.
- Unity YAML 병합 도구(`unityyamlmerge`)는 도입하지 않았다. Scene/Prefab 충돌 방어는 §5.5의 lock 선언이다 (도입 논의는 부록 C-2).
- `.meta` 파일은 항상 에셋과 함께 커밋한다. 누락 시 다른 팀원 환경에서 참조가 끊어진다. 임의로 만들거나 삭제하지 않으며 에셋과 함께 이동한다.

---

## 6. 긴급 수정, 되돌리기, 예외 흐름

### 6.1 긴급 버그

진행 중인 Task와 분리해 즉시 처리해야 하는 긴급 버그는 예외적으로 해당 모듈 `main`에서 `fix/S15P21E101-<Task>-<설명>` 임시 브랜치를 분기하고 같은 모듈 `main`으로 MR을 보낸다.

- `[Fix]` Task를 먼저 준비하고 브랜치·커밋·MR에 번호를 연결한다.
- **직접 push 예외는 허용하지 않는다.** 긴급 상황에서도 MR을 경유한다.
- 긴급 버그가 모듈 `main`에 병합되면 **해당 변경을 진행 중인 모듈 `dev`에도 merge**해 수정이 다음 통합에서 사라지지 않게 한다.
- 이 경로는 전체 `main`을 거치지 않는다. 전체 `main`에는 다음 통합 창구에 함께 올라간다.
- 결함이 여러 모듈에 걸쳐 있으면 각 모듈 담당자가 자기 모듈에서 같은 절차를 수행한다.

### 6.2 되돌리기

- 잘못된 MR이나 merge commit을 되돌릴 때는 **해당 merge commit을 revert하는 새 커밋**을 만든다.
- 공유 브랜치에서 reset, rebase, 강제 push로 이미 공개된 이력을 제거하지 않는다.
- revert도 Task를 만들어 번호를 연결한다.

### 6.3 F의 QA·문서 흐름

- F는 `QA/dev`나 `QA/main` 같은 전담 모듈 브랜치를 사용하지 않는다.
- 독립 QA·문서 작업은 최신 전체 `main`에서 Task 단위 임시 브랜치(`<type>/S15P21E101-<Task 번호>-<설명>`)를 만들고 전체 `main`으로 MR을 보낸다.
- 버그 수정과 에셋 통합은 해당 기능을 소유한 모듈 `dev`에서 진행한다.
- `test/*` 검증 브랜치는 자유롭게 생성할 수 있다.

### 6.4 브랜치 준비 대기

원격에 담당 모듈 `dev` 브랜치가 아직 없으면 임의로 대체 브랜치에서 작업하지 말고 팀의 브랜치 준비를 기다린다.

### 6.5 미추적 지침 파일 예외

개인용으로 미추적 상태를 유지하는 지침 파일(`AGENTS.md`, `GAME_RULES.md`, `JIRA_RULES.md`, `GIT_RULES.md`)의 작성과 보완은 `main` 직접 수정 금지의 예외로 허용한다.

- 이 예외 파일들은 스테이징, 커밋, 푸시하지 않는다.
- 저장소의 `docs/` 아래에 같은 이름의 추적 파일이 별도로 존재한다. 어느 문서가 기준인지는 §7을 따른다.
- 추적 파일이나 팀 공유 저장소 문서로 전환하는 순간 일반 티켓·브랜치 규칙을 적용한다.
- 배포는 §0의 방식을 따른다.

---

## 7. 문서 권위와 충돌 처리

Git 작업 기준은 이 문서 하나다.

| 문서 | 상태 | 위상 |
| --- | --- | --- |
| 이 문서 (미추적 `GIT_RULES.md`, §0 배포본) | 미추적, 개정 이력 관리 | **Git 작업 기준** |
| `docs/GIT_RULES.md`, `docs/AGENTS.md`, `docs/GAME_RULES.md`, `docs/JIRA_RULES.md` (추적본) | 추적 | 이 문서와 다르면 **이 문서를 따르고** 차이를 팀 채널에 보고. 추적본 정리는 부록 D-3 |
| `docs/git_branch_guide.md` | 추적 | 아래 항목만 유효한 참고 규칙 |

- `docs/git_branch_guide.md`에서는 모듈별 담당자 매핑, 모듈 안정화 `main`, Scene·Prefab 소유권, Force Text·Visible Meta Files와 Git LFS 원칙만 유효한 참고 규칙으로 사용한다.
- `docs/git_branch_guide.md`의 GitHub, Pull Request(PR), GitHub Free 브랜치 보호, `.github/CODEOWNERS` 경로 안내는 오래된 내용이므로 따르지 않는다. 현재 기준은 SSAFY GitLab, Merge Request(MR), 저장소 루트의 `CODEOWNERS`다.
- 실제 GitLab 원격과 브랜치가 이 문서와 다르면 임의로 고치거나 전환하지 말고 읽기 전용으로 확인한 뒤 차이를 사용자에게 보고한다.

---

## 부록 A. 체크리스트

### 승격 MR 전 (모듈 `dev` → 모듈 `main`)

- [ ] 지난 승격 이후 `dev`에 새로 병합된 내용이 있다 (없으면 오늘은 승격 없음)
- [ ] 포함된 Task가 Jira에서 모두 `완료` 상태다
- [ ] 미완성 기능은 비활성 상태이고 MR 본문에 기재했다 (없으면 "없음")
- [ ] §3.2 Green Gate 전 항목 통과 (미통과 시 보류 + 스크럼 공유)
- [ ] 제목에 대표 Task 번호, 본문에 전체 Task 번호 기재
- [ ] 타인 1명 리뷰어 지정 (§1.2 담당자 표 기준 수동 지정)
- [ ] 월/목이면 통합 창구 개시 전에 완료했다

### 통합 MR 전 (모듈 `main` → 전체 `main`)

- [ ] 모듈 QA 완료
- [ ] `testmain`이 전체 `main`과 동일한지 확인 (`git rev-list --count origin/testmain..origin/main` = 0)
- [ ] 일회용 브랜치에서 리허설 실행
- [ ] 리허설 결과를 MR 본문에 첨부
- [ ] 리허설 브랜치 삭제
- [ ] 병합 순서를 팀 채널에 공지
- [ ] 앞선 병합이 있었으면 리허설 재실행
- [ ] 계약 변경(§5.3) 또는 공동 파일 변경(§5.1) 포함 여부를 본문에 명시

### 전체 `main` 병합 직후

- [ ] `main` → `testmain` merge-forward 완료
- [ ] 팀 채널 공지 (커밋 해시, 병합 Task, 발견 이슈 티켓)
- [ ] §3.7 조건에 해당하면 전 모듈 동기화 필요를 공지

---

## 부록 B. 자주 쓰는 명령

`<Module>`은 자기 모듈 브랜치 경로로 바꿔 쓴다.

```bash
# 기능 브랜치 생성
git checkout <Module>/dev && git pull origin <Module>/dev
git checkout -b feat/S15P21E101-<Task>-<설명>

# 신규 브랜치 최초 push
git push --set-upstream origin feat/S15P21E101-<Task>-<설명>

# testmain이 main과 같은지 확인 (0이 나와야 리허설 가능)
git fetch origin
git rev-list --count origin/testmain..origin/main

# 통합 리허설
git checkout -b test/integration-$(date +%Y%m%d) origin/testmain
git merge origin/<Module>/main
# 검증 후
git checkout main && git branch -D test/integration-$(date +%Y%m%d)

# main → testmain merge-forward (전체 main 병합 직후, 권한자만)
git checkout main && git pull origin main
git checkout testmain && git pull origin testmain
git merge main && git push origin testmain

# 내 모듈이 전체 main과 얼마나 떨어져 있는지
git fetch origin
git rev-list --left-right --count origin/main...origin/<Module>/main
# 출력: "<main에만 있는 커밋 수>  <모듈 main에만 있는 커밋 수>"

# 두 모듈이 같은 파일을 건드렸는지 미리 확인 (충돌 예측)
git diff --name-only origin/main...origin/<ModuleA>/main | sort > /tmp/a
git diff --name-only origin/main...origin/<ModuleB>/main | sort > /tmp/b
comm -12 /tmp/a /tmp/b
# 출력된 파일이 충돌 후보다

# 잘못된 merge commit 되돌리기
git revert -m 1 <merge-commit-hash>
```

---

## 부록 C. 미결정 항목

팀 합의로 정한 뒤 본문에 반영하고 이 표에서 지운다.

| # | 항목 | 비고 |
| --- | --- | --- |
| C-1 | 통합 창구 시각과 아침 승격 마감 시각 | 월/목 창구를 몇 시에 열지, 평일 아침 승격을 몇 시까지 마칠지. 확정 전까지 스크럼에서 조율 |
| C-2 | `unityyamlmerge` 도입 | `.gitattributes` 한 줄로 끝나지 않는다 — 팀원 전원이 로컬 `.gitconfig`에 Unity 설치 경로의 `UnityYAMLMerge` 도구를 등록해야 하며, 한 명이라도 빠지면 그 환경만 조용히 기본 병합으로 떨어진다. 도입 시 설정 절차와 전원 확인을 §5.6에 추가 |
| C-3 | `EditorBuildSettings.asset` / `InputSystem_Actions.inputactions` 소유자 지정 | §5.4의 "소유자에게 통보" 절차가 실제로 작동하려면 필요. Scene 목록은 Level, 입력은 Player가 자연스러우나 팀 결정 필요 |

## 부록 D. 정리·이행 항목 (일회성)

이 문서 도입에 따라 한 번만 수행하면 되는 작업이다. 완료하면 이 표에서 지운다.

| # | 항목 | 내용 |
| --- | --- | --- |
| D-1 | `testmain` 생성 | §4.2 절차로 생성 + 보호 설정. 모든 모듈 `main`이 전체 `main`에 병합된 발산 없는 시점에 만들면 즉시 정합한다 |
| D-2 | `CODEOWNERS` 정비 | 소유자를 실제 GitLab 계정으로 교체, 패턴은 한 줄에 하나로 분리, 존재하지 않는 경로(`Assets/UI/`, `Assets/Audio/`, `Assets/ImportedAssets/`) 정리. §5.1 공동 파일이므로 팀 채널 공지 후 별도 Task로 진행. 완료 시 §3.6을 자동 지정으로 전환 |
| D-3 | `docs/` 추적본 4개 정리 | 미추적 개인 지침 파일과 이름이 같아 혼동을 부른다. 추적본 삭제(Task 필요) 또는 개인 파일명 변경(`*.local.md`) 중 선택 |
| D-4 | 병합 완료된 잔존 기능 브랜치 삭제 | `chore/S15P21E101-16-18-clean-for-main`, `chore/S15P21E101-19-clean-for-main`, `chore/S15P21E101-31-clean-for-main`, `chore/S15P21E101-42-43-51-clean-for-main`, `design/S15P21E101-35-common-hud-wireframe`, `design/S15P21E101-36-role-introduction-card`, `docs/S15P21E101-44-hud-design-handoff` — 담당자 확인 후 원격에서 삭제 |
