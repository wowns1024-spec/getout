# 비대칭 파티게임 - Git 브랜치 전략 및 실무 가이드 (Git Branch Strategy & Workflow Guide)

본 문서는 6인 팀(Java 전공자 J1·J2·J3 + Python 비전공자 D·E·F)의 일관성 있고 안정적인 유니티 소스 코드 통합을 위한 Git 브랜치 운용 방식과 상세 실무 작업 흐름을 정의합니다. 모든 팀원은 본 가이드라인에 따라 깃 작업을 진행해 주시기 바랍니다.

---

## 0. 담당자 · 모듈 태그 매핑

브랜치명·커밋 메시지·Jira 티켓에서 공통으로 쓰는 모듈 태그입니다. `jira_convention.md`와 동일한 표를 사용합니다.

| 담당자 | 역할 | 모듈 태그 | 모듈 메인 브랜치 |
| --- | --- | --- | --- |
| J1 | 시스템·네트워크 리드 | `Network` | `Network/main` |
| J2 | 플레이어·전투 시스템 | `Player` | `Player/main` |
| J3 | 인터랙션·기믹 프로그래머 | `Interaction` | `Interaction/main` |
| D | 레벨 디자이너 | `Level` | `Leveldesign/main` |
| E | UI/UX·사운드 프로그래머 | `UI` | `UX/UISound/main` |
| F (9~3 근무) | QA·에셋 통합·문서화 | `QA` | 전담 브랜치 없음 (아래 1.2 참고) |

> 모듈 태그(`Network`, `Player`, `Interaction`, `Level`, `UI`, `QA`)는 `jira_convention.md`와 공유하므로 변경하지 않았습니다. 브랜치 이름과 태그가 일대일로 같지 않아도 무방합니다.

---

## 1. Git 브랜치 구조 및 전략

각 담당자가 독립적인 개발 공간을 보장받고, 메인 배포 브랜치(`main`)의 안정성을 극대화하기 위해 **모듈별 메인 브랜치 체제**를 사용합니다.

```
                  ┌── Network/main ────── (J1: 시스템·네트워크)
                  ├── Player/main ─────── (J2: 플레이어·전투)
[main] (배포용) ──┼── Interaction/main ── (J3: 인터랙션·기믹)
                  ├── Leveldesign/main ── (D: 레벨 디자인)
                  └── UX/UISound/main ─── (E: UI/UX·사운드)
```

* **`main` (최종 통합 배포 브랜치)**: 매주 체크포인트(산출물 확정) 또는 최종 제출 시점에 각 모듈의 `*/main` 브랜치를 병합하는 브랜치입니다. 태그로 `v-week1` ~ `v-week5`를 남겨 주차별 스냅샷을 관리합니다. 직접 Push 및 머지가 제한되는 보호 브랜치입니다.
* **`*/main` (모듈별 메인 브랜치)**: 각 담당자가 자신의 기능 브랜치를 최종 병합하는 작업 기준 브랜치입니다. 4주차부터는 "전체 통합 빌드 데일리 병합" 원칙에 따라 매일 `main`으로 병합합니다.
* **기능 개발 브랜치**: 개별 기능 및 태스크를 개발하기 위해 모듈 메인 브랜치에서 분기하여 생성하는 작업 브랜치입니다.

### 1.1 모듈별 브랜치 체제에서 달라지는 점 (중요)

기존 그룹별 체제(`prog/main` 등)와 달리 모듈 브랜치는 **사실상 1인 1브랜치**입니다. 따라서 아래 두 가지를 반드시 지켜 주세요.

1. **리뷰 지점이 바뀝니다.** 기능 브랜치 → `모듈/main` PR은 담당자 본인이 승인·병합해도 됩니다. 대신 **`모듈/main` → `main` 병합 PR에서는 반드시 다른 팀원 1명 이상의 리뷰**를 받습니다. 이 지점이 유일한 실질 리뷰 게이트이므로 생략하면 통합 품질이 무너집니다.
2. **통합 주기를 더 짧게 가져가야 합니다.** 브랜치가 3개에서 5개로 늘어난 만큼 서로 갈라지는 속도도 빨라집니다. 1~3주차에도 **최소 주 2회는** `main`으로 병합해 격차를 좁혀 주세요.

### 1.2 F(QA)의 작업 방식

QA·에셋 통합·문서화 담당인 F에게는 전담 모듈 브랜치를 두지 않습니다. 대신 다음과 같이 작업합니다.

* **문서 작업**: `main`에서 직접 분기해 `docs/...` 브랜치를 만들고 `main`으로 PR을 보냅니다.
* **버그 수정·에셋 통합**: 해당 기능을 소유한 모듈 브랜치에서 분기해 그 모듈 브랜치로 PR을 보냅니다. (예: 네트워크 버그 → `Network/main`에서 분기)
* **통합 빌드 검증**: 항상 `main` 기준으로 테스트하고, 발견한 이슈는 Jira 티켓으로 담당 모듈에 배정합니다.

> ⚠ **GitHub Free 플랜 + Private 저장소 주의사항**
> Private 저장소는 GitHub Free 플랜에서 브랜치 보호 규칙(필수 PR 리뷰, 직접 push 차단, CODEOWNERS 강제)을 설정할 수 없습니다. 저장소를 Public으로 전환하거나 GitHub Education/Team 플랜을 적용하지 않는 한, 위 "보호 브랜치"는 기술적 강제가 아니라 **팀 컨벤션**입니다 — `main`·`*/main`에 직접 push하지 않는다는 규칙을 반드시 지켜 주세요.

> ℹ️ **`UX/UISound/main` 브랜치 이름 참고**
> 슬래시가 두 번 들어가도 Git에서는 정상 동작합니다. 다만 `UX`라는 이름의 브랜치는 동시에 존재할 수 없습니다(같은 이름을 디렉터리와 파일로 함께 쓸 수 없기 때문). 자동완성이 길어지는 것이 불편하다면 `UXSound/main`처럼 슬래시를 하나로 줄이는 것도 방법입니다.

### 씬(Scene)·프리팹은 브랜치 분리로도 완전히 해결되지 않습니다

Unity의 `.unity`/`.prefab` 파일은 FE/BE처럼 코드 영역이 물리적으로 분리되지 않고 하나의 프로젝트 안에서 공유됩니다. 모듈별로 브랜치를 나눠도 맵 마스터 씬은 **D가 소유**하고, 다른 팀원은 자신의 기능을 테스트용 별도 씬(예: `NetworkTestScene`, `CombatTestScene`)에서 작업한 뒤 완성된 프리팹만 PR로 마스터 씬에 배치 요청하는 것을 원칙으로 합니다. 담당 폴더는 저장소 루트의 `.github/CODEOWNERS`에 아래와 같이 지정되어 있습니다.

```
/Assets/Scripts/Network/       @J1
/Assets/Scripts/Player/        @J2
/Assets/Scripts/Interaction/   @J3
/Assets/Scenes/                @D
/Assets/UI/  /Assets/Audio/    @E
/Assets/ImportedAssets/ /Docs/ @F
```

---

## 2. 저장소 최초 설정 (한 번만)

Unity 프로젝트 특성상 아래 두 가지는 팀 전체가 최초 1회 반드시 맞춰야 합니다. 누락되면 씬/에셋 충돌이 복구 불가능한 수준으로 커집니다.

1. **씬을 텍스트로 저장**: Unity Editor → `Edit → Project Settings → Editor`
   - Asset Serialization Mode → **Force Text**
   - Version Control Mode → **Visible Meta Files**
2. **Git LFS 설치 및 대용량 에셋 추적** (전원 로컬에서 1회)
   ```bash
   git lfs install
   git lfs track "*.psd" "*.png" "*.jpg" "*.tga" "*.exr"
   git lfs track "*.fbx" "*.wav" "*.mp3" "*.mp4" "*.ttf"
   git add .gitattributes
   git commit -m "chore: Git LFS 트래킹 설정"
   ```
3. **.gitignore**: 저장소 생성 시 GitHub의 Unity 템플릿을 사용하거나, 루트에 `Library/`, `Temp/`, `Obj/`, `Build/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.sln`, `.vs/` 등을 반영합니다.

---

## 3. 기능 개발 브랜치 생성 규칙

모든 개별 작업은 반드시 지라(Jira) 티켓과 매핑되도록 브랜치 이름을 생성해야 합니다.

### 3.1 브랜치 명명 컨벤션
* **형식**: `[접두사]/[Jira티켓번호]-[간단한작업명]`
* **주요 접두사(Prefix)**:
  * `feat`: 새로운 기능 구현 및 개발 (예: `feat/PARTY-12-networking-poc`)
  * `fix`: 버그 및 오동작 수정 (예: `fix/PARTY-45-socket-error`)
  * `docs`: 문서 작성 및 보완 (예: `docs/PARTY-8-gdd-update`)
  * `design`: UI 퍼블리싱 및 이펙트/사운드 연동 (예: `design/PARTY-30-map-ui`)
  * `refactor`: 가독성 및 성능 개선 등 구조 변경 (예: `refactor/PARTY-52-state-machine`)
  * `chore`: 빌드, LFS, 라이브러리 등 단순 설정 (예: `chore/PARTY-2-lfs-setup`)
  * `test`: 테스트 코드/플레이테스트 스크립트 (예: `test/PARTY-60-playtest-log-parser`)

`PARTY`는 Jira 프로젝트 키 예시입니다. 실제 프로젝트 키로 교체해서 사용하세요.

---

## 4. 실무 Git 작업 흐름 (Step-by-Step)

개발 작업을 시작하고 완료하기까지의 표준 깃 워크플로우 6단계입니다. 아래는 J1(`Network/main`) 기준 예시이며, 나머지 담당자는 자신의 모듈 메인 브랜치(`Player/main`, `Interaction/main`, `Leveldesign/main`, `UX/UISound/main`)로 바꿔 동일하게 적용합니다.

### 1단계: 모듈 메인 브랜치 최신화
새로운 브랜치를 생성하기 전에, 로컬의 모듈 메인 브랜치로 이동하여 원격 저장소의 최신 변경 내용을 다운로드합니다.
```bash
# 1. 모듈 메인 브랜치로 이동
git checkout Network/main

# 2. 최신 코드 가져오기
git pull origin Network/main
```

### 2단계: 기능 개발 브랜치 생성 및 이동
최신화된 모듈 메인 브랜치를 기준으로 새 작업 브랜치를 만들고 이동합니다.
```bash
# 지라 티켓 번호를 포함해 명명
git checkout -b feat/PARTY-12-networking-poc
```

### 3단계: 커밋 및 작업 진행 (Jira 티켓 연동)
코드를 수정하고 커밋을 생성합니다. Jira 티켓에 해당 커밋과 코드가 자동으로 연동되도록 **커밋 메시지 맨 앞에 대괄호로 Jira 티켓 번호**를 남겨야 합니다.
* **커밋 메시지 서식**: `[Jira티켓번호] 접두사: [모듈] 작업 내용 요약`
```bash
# 1. 수정한 파일 스테이징
git add .

# 2. 지라 연동 규칙에 맞춰 커밋
git commit -m "[PARTY-12] feat: [Network] 2인 접속 PoC 구현"
```

### 4단계: 원격 저장소 푸시
로컬 작업을 마치면 기능 개발 브랜치를 원격(GitHub)에 푸시합니다.
```bash
git push origin feat/PARTY-12-networking-poc
```

### 5단계: GitHub에서 Pull Request(PR) 생성 및 병합
1. GitHub 저장소에 접속하여 푸시된 브랜치 오른쪽에 나타나는 **`Compare & pull request`** 버튼을 누릅니다.
2. **Base 브랜치 설정에 주의해 주세요**:
   * **Compare(Source) 브랜치**: `feat/PARTY-12-networking-poc`
   * **Base(Target) 브랜치**: **`Network/main`** (최종 통합 브랜치인 `main`이 아닌, 본인의 모듈 메인 브랜치로 보냅니다.)
3. PR 템플릿(개요, 작업 상세 내용, 완료 기준 및 테스트 결과)을 채워 넣고 생성합니다. 관련 폴더가 `.github/CODEOWNERS`에 등록돼 있다면 담당자가 리뷰어로 자동 제안됩니다.
4. 모듈 브랜치는 담당자 본인이 병합해도 되지만, **`모듈/main` → `main` 병합 PR은 반드시 다른 팀원 1명 이상의 리뷰와 승인**을 받은 뒤 **`Merge pull request`** 버튼을 클릭합니다.

### 6단계: 로컬 환경 정리 및 최신화
병합이 완료되면 로컬 PC에서 예전 작업 브랜치를 정리하고 다시 최신 상태로 유지합니다.
```bash
# 1. 모듈 메인 브랜치로 복귀
git checkout Network/main

# 2. 병합된 최신 코드 가져오기
git pull origin Network/main

# 3. 로컬에서 다 쓴 작업 브랜치 삭제
git branch -d feat/PARTY-12-networking-poc

# 4. 원격에서 병합 후 삭제된 찌꺼기 브랜치 정보 로컬에서 정리
git fetch -p
```

---

## 5. 자주 발생하는 상황별 Git 팁 및 문제 해결

### 💡 실수로 커밋 메시지를 잘못 적었을 때
가장 최근에 작성한 커밋 메시지의 내용을 수정하고 싶다면 아래 명령어로 수정 창을 띄울 수 있습니다.
```bash
git commit --amend
```
*이미 원격 저장소에 푸시(`git push`)를 한 후에 수정했다면 수정 후 `git push origin <브랜치명> --force`로 강제 업데이트가 필요합니다. (주의해서 사용해 주세요)*

### 💡 임시로 작업을 멈추고 다른 브랜치로 전환해야 할 때
작업을 완수하지 못해 커밋하기 애매한 상황에서 급히 다른 브랜치로 가야 할 경우, 수정 중인 코드를 임시 저장소에 보관해 둘 수 있습니다.
```bash
# 1. 수정 중인 코드 임시 보관
git stash

# 2. 다른 브랜치로 전환해서 작업 가능
git checkout Network/main

# 3. 다시 내 작업 브랜치로 돌아와 임시 저장했던 코드 꺼내기
git checkout feat/PARTY-12-networking-poc
git stash pop
```

### 💡 원격 저장소(GitHub)에서 삭제된 브랜치가 계속 조회될 때
웹페이지에서 머지 완료되어 지워진 브랜치가 로컬 터미널에서 계속 조회된다면, 다음 명령어로 원격 서버의 실시간 동기화 상태를 가져와 찌꺼기 목록을 제거할 수 있습니다.
```bash
git fetch -p
```

### 💡 타 모듈의 최신 연동 코드(최종 main)가 내 개발 브랜치에 필요할 때 (안전한 3단계 동기화)
기능 개발 중에 다른 모듈 담당자가 최종 `main`에 머지한 최신 코드(예: D가 반영한 새 맵 블록아웃)가 내 로컬 환경에 연동을 위해 필요한 경우가 있습니다.

이때, 내 기능 브랜치(`feat/PARTY-12-networking-poc`) 안에서 바로 `git pull origin main`을 실행하면 **절대 안 됩니다.**
* **이유**: 내 기능 브랜치는 나중에 `Network/main`으로 머지되어야 합니다. 여기에 `main`을 직접 부어버리면, `Network/main`에 존재하지 않는 타 모듈(레벨, UI/사운드 등)의 대량 코드가 내 브랜치에 유입됩니다. 이 상태로 PR을 생성하면 **내가 짜지 않은 남의 코드까지 내 PR의 변경 이력(Diff)에 섞여 나와 코드 리뷰가 불가능**해집니다.

이를 방지하기 위한 **가장 안전한 3단계 동기화 실무 워크플로우**입니다:

#### 1단계: 내 모듈 메인 브랜치로 이동 및 최신화
우선 내 모듈 메인 브랜치(`Network/main`)로 이동한 후, 원격의 모듈 메인 코드를 pull 받습니다.
```bash
git checkout Network/main
git pull origin Network/main
```

#### 2단계: 최종 배포 브랜치(main)의 코드를 내 모듈 메인에 병합
원격의 최종 `main` 변경분을 내 모듈 메인 브랜치(`Network/main`)에 합쳐 기준을 최신화합니다.
```bash
git pull origin main
```

#### 3단계: 내 작업 브랜치로 이동 후, 최신화된 모듈 메인을 내 브랜치에 병합
최종 `main`까지 모두 수용된 최신 상태의 모듈 메인(`Network/main`)을 내 작업 브랜치에 merge해 줍니다.
```bash
git checkout feat/PARTY-12-networking-poc
git merge Network/main
```
이렇게 하면 내 로컬에서 안전하게 충돌을 해결할 수 있으며, 나중에 GitHub에 올렸을 때도 **정확히 내가 작업한 코드만 깔끔하게 변경 이력(Diff)에 남아** 리뷰받기 매우 편해집니다.

### 💡 씬/프리팹 병합이 꼬였을 때 (UnityYAMLMerge)
분업 규칙(1장)을 지켰는데도 부득이하게 씬이 겹쳤다면, Unity 설치 폴더의 `UnityYAMLMerge`를 git mergetool로 등록해 자동 병합을 시도할 수 있습니다. 다만 이는 최후 수단이며, 우선은 D에게 먼저 알리고 마스터 씬을 기준으로 재작업하는 것이 더 안전합니다.
```bash
git config merge.tool unityyamlmerge
git config mergetool.unityyamlmerge.trustExitCode false
git config mergetool.unityyamlmerge.cmd \
  '"<Unity설치경로>/Editor/Data/Tools/UnityYAMLMerge" merge -p "$BASE" "$REMOTE" "$LOCAL" "$MERGED"'
```
