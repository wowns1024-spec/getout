using System;
using System.Collections.Generic;
using GetOut.Network;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>B7의 실제 관전 진입/카메라 연결부가 명시적으로 생성한다. 자체 탈출 판정이나 자동 생성은 하지 않는다.</summary>
    public sealed class SpectatorHudRuntime : MonoBehaviour
    {
        private NetworkServices _services;
        private string _context;
        private StringTable _ko, _en;
        private SpectatorHudSource _source;
        private bool _active, _rail, _input, _reduceMotion;

        private readonly List<InputActionReference> _references = new();
        private InputActionAsset _actions;
        private GameObject _events;
        private EventSystem _previousEvents;
        private GameObject _previousSelection;
        private bool _previousEnabled;

        public SpectatorHudView View { get; private set; }
        public PlayerId SelectedTarget => _source?.SelectedTarget ?? PlayerId.None;
        public event Action<PlayerId> SelectionChanged;
        public SpectatorHudSnapshot CurrentSnapshot => _source?.CurrentSnapshot ?? default;
        public void Initialize(NetworkServices services, string contextId)
        {
            if (_context != null) throw new InvalidOperationException("관전 HUD 중복 초기화");
            if (services == null || string.IsNullOrEmpty(contextId)) throw new ArgumentException("관전 서비스/경기 문맥이 필요합니다.");
            _services = services; _context = contextId;
            _ko = Resources.Load<StringTable>("UI/SpectatorKo"); _en = Resources.Load<StringTable>("UI/SpectatorEn");
            if (_ko == null || _en == null) throw new InvalidOperationException("관전 번역 테이블이 없습니다.");
            View = gameObject.AddComponent<SpectatorHudView>(); UiLanguage.Initialize();
            if (isActiveAndEnabled) Connect();
        }
        public void SetPresentation(bool active, bool railVisible, bool inputEnabled, bool reduceMotion = false)
        {
            _active = active; _rail = railVisible; _input = inputEnabled; _reduceMotion = reduceMotion; Refresh();
        }
        private void Connect()
        {
            if (_source != null || _context == null || _services == null) return;
            _source = new SpectatorHudSource(_services, gameObject.scene.handle, _context);
            _source.SelectionChanged += ForwardSelection;
            UiLanguage.Changed += OnLanguage;
            View.Bind(_source);
            // ★ View.Bind 뒤에 붙인다. 같은 Changed 를 뷰도 듣는데 뷰가 먼저 돌아야
            // 버튼의 interactable 이 갱신되고, ApplyFocus 가 그 값을 보고 판단한다.
            _source.Changed += ApplyFocus;
            Refresh();
            // 구독을 붙이기 전에 정해진 선택이 있으면 알림이 오지 않는다(소스 생성자가 이미 Refresh 한다).
            // 지금 값을 한 번 올려 그 구멍을 막는다 — 같은 값이면 게시판이 알림을 건너뛰므로 헛일이 아니다.
            PublishTarget(_source.SelectedTarget);
        }
        private void Refresh()
        {
            if (_source == null) return;
            _source.SetCopy(UiLanguage.IsKorean ? _ko : _en);
            _source.SetPresentation(_active && UiLanguage.IsReady, _rail, _input, _reduceMotion);
            SetEvents(_active && _input);
        }
        private void OnLanguage(bool korean) => Refresh();

        /// <summary>
        /// 선택이 바뀌면 <b>게시판에 먼저 올리고</b> 우리 구독자에게 알린다.
        ///
        /// <para>
        /// 게시가 먼저인 이유: 관전 카메라(-444)가 이 게시판을 보고 움직인다. 우리 구독자(B7 진입부)가
        /// 반응할 때는 카메라가 이미 새 대상을 보고 있는 편이 낫다 — 반대로 두면 한 프레임 동안
        /// 「HUD 는 새 사람, 화면은 옛 사람」이 된다.
        /// </para>
        /// </summary>
        private void ForwardSelection(PlayerId id)
        {
            PublishTarget(id);
            SelectionChanged?.Invoke(id);
        }

        /// <summary>
        /// 지금 관전 대상을 <see cref="LocalSpectatorTarget"/> 에 올린다 — <b>관전 카메라(-444)가 읽는
        /// 유일한 통로다.</b>
        ///
        /// <para>
        /// <b>왜 여기인가.</b> 대상을 고르는 것은 <see cref="SpectatorHudSource"/> 지만 그쪽은 순수한
        /// 표시 모델이고(주석: "선택은 로컬 표현이며 카메라 전환/관전 진입 판정이 아니다"), 씬 핸들도
        /// 수명도 우리가 쥔다. 게시판은 <b>게시자 동일성</b>으로 소유권을 가리므로(늦은 <c>Clear</c> 가
        /// 남의 게시를 지우지 않게) 살아 있는 개체가 게시자여야 한다 — 그게 이 컴포넌트다.
        /// </para>
        ///
        /// <para>
        /// <b>지우는 문은 <c>Clear</c> 하나다.</b> 게시판은 <c>Set</c> 에 유효한 대상만 받는다 —
        /// <see cref="PlayerId.None"/> 을 넣으면 오류를 남기고 아무것도 바꾸지 않는다.
        /// 관전 대상이 없어진 것(후보 소진·관전 종료)은 게시 취소이므로 <c>Clear</c> 로 간다.
        /// </para>
        /// </summary>
        private void PublishTarget(PlayerId id)
        {
            int scene = gameObject.scene.handle;
            if (id.IsValid) { LocalSpectatorTarget.Set(scene, this, id); }
            else { LocalSpectatorTarget.Clear(scene, this); }
        }
        private void OnEnable() => Connect();
        private void OnDisable() => Disconnect();
        private void OnDestroy()
        {
            Disconnect(); SelectionChanged = null;
            foreach (var reference in _references) { if (reference != null) { Destroy(reference); } }
            _references.Clear();
            _actions?.Disable();
            if (_actions != null) { Destroy(_actions); }
            _actions = null;
        }
        private void Disconnect()
        {
            UiLanguage.Changed -= OnLanguage;
            if (_source != null) { _source.Changed -= ApplyFocus; }
            // 화면을 접을 때 EventSystem 도 같이 돌려놓는다. 안 하면 관전이 끝난 뒤에도
            // 우리 것이 current 로 남아, 결과 화면이 그것을 「직전 것」으로 저장한다.
            SetEvents(false);
            if (View != null) View.Bind(null);
            _source?.Dispose(); _source = null;
            // 화면을 접으면 게시도 거둔다. Dispose 는 <b>대상이 있었을 때만</b> 선택 알림을 내므로
            // 그것만 믿으면 대상 없이 접힌 경우가 새고, 무엇보다 OnDisable·OnDestroy 로 우리가
            // 사라지는 길이 있다. 소유자가 아니면 게시판이 알아서 아무것도 하지 않는다.
            LocalSpectatorTarget.Clear(gameObject.scene.handle, this);
        }

        // ────────────────────────────────────────────────────────────
        //  관전 화면의 EventSystem
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// 관전 화면이 <b>제 EventSystem 을 세운다</b> (S15P21E101-397 후속).
        ///
        /// <para>
        /// 🔴 <b>버튼이 멀쩡한 것과 클릭이 배달되는 것은 다른 일이다.</b> 관전 진입 직후
        /// <c>EventSystem.current</c> 가 <b>null</b> 이라 「다음 ▶」이 눌리지 않았다. 버튼 쪽 값은
        /// 그때도 전부 살아 있었다 — <c>active=True rail=True input=True canNext=True hasTarget=True</c>
        /// (Network 조사 보고 2026-09-21). 예외도 로그도 안 남아 「반응 없음」으로만 보인다.
        /// </para>
        ///
        /// <para>
        /// <b>같은 결함이 결과 화면에서 한 번 있었다</b>(2026-09-17). 그때 <see cref="ResultScreenRuntime"/>
        /// 주석에 적어 둔 대로 <b>본게임 씬에는 EventSystem 이 없다</b> — 이 저장소의 어느 <c>.unity</c>
        /// 파일에도 배치돼 있지 않고 만드는 곳은 전부 런타임이다. 관전만 그 자리가 비어 있었다.
        /// </para>
        ///
        /// <para>
        /// <b>검사 도구가 그 구멍을 덮고 있었다.</b> <c>Editor/SpectatorHudCheck</c> 가 EventSystem 이
        /// 없으면 <b>직접 만들어서</b> 검사했다. 도구가 틀린 것이 아니라 도구가 그 조건을 공급하고
        /// 있었다 — 같이 고쳐서 이제 런타임이 세우는지를 검사한다.
        /// </para>
        ///
        /// <para>
        /// ★ <b>이미 세워 두었으면 다시 인수하지 않는다.</b> 결과 화면과 ESC 메뉴는 화면이 열릴 때
        /// 한 번만 부르지만 <b>관전의 <see cref="Refresh"/> 는 언어 전환·명부 갱신마다 불린다.</b>
        /// 그때마다 인수하면 ESC 메뉴가 열어 둔 EventSystem 을 빼앗아 메뉴 버튼이 죽는다.
        /// </para>
        /// </summary>
        private void SetEvents(bool shown)
        {
            if (!shown) { RestoreEvents(); return; }

            PrepareEvents();
            if (_events == null) { return; }
            if (_events.activeSelf) { ApplyFocus(); return; }

            _previousEvents = EventSystem.current;
            if (_previousEvents != null)
            {
                _previousSelection = _previousEvents.currentSelectedGameObject;
                _previousEnabled = _previousEvents.enabled;
                _previousEvents.enabled = false;
            }

            _events.SetActive(true);
            EventSystem.current = _events.GetComponent<EventSystem>();
            ApplyFocus();
        }

        /// <summary>
        /// 입력 액션은 인게임 메뉴가 쓰는 것을 그대로 읽는다. <b>새 에셋을 만들지 않는다</b> —
        /// 두 벌이 되면 키를 한쪽만 고치는 날이 온다. 결과 화면도 같은 것을 읽는다.
        /// </summary>
        private void PrepareEvents()
        {
            if (_events != null) { return; }

            var json = Resources.Load<TextAsset>("UI/InGameMenuInput");
            // 여기서 던지지 않는다. 입력 에셋이 없다고 관전 HUD 자체가 사라지면 남은 경기를
            // 아예 못 보게 된다 — 화면은 남기고 버튼만 죽는 편이 낫다.
            if (json == null) { Debug.LogError("[관전] UI 입력 에셋이 없어 버튼을 받을 수 없습니다."); return; }

            _actions = InputActionAsset.FromJson(json.text);
            _events = new GameObject("SpectatorEvents");
            _events.SetActive(false);
            _events.transform.SetParent(transform, false);
            _events.AddComponent<EventSystem>();

            var module = _events.AddComponent<InputSystemUIInputModule>();
            module.actionsAsset = _actions;
            module.point = Reference("Point");
            module.leftClick = Reference("Click");
            module.move = Reference("Navigate");
            module.submit = Reference("Submit");
            module.scrollWheel = Reference("ScrollWheel");
            // ★ Cancel 은 묶지 않는다. 관전 중에도 Esc 는 인게임 메뉴를 여는 키다 —
            // 여기서 소비하면 관전 중에만 메뉴가 안 열린다.
            module.cancel = null;
        }

        private InputActionReference Reference(string name)
        {
            var reference = InputActionReference.Create(_actions.FindAction("UI/" + name, true));
            _references.Add(reference);
            return reference;
        }

        /// <summary>
        /// 남의 것을 되돌린다. <b>내 것이 current이거나 내 비활성화 뒤 current가 없을 때만</b> 손댄다 —
        /// 결과 화면이나 ESC 메뉴가 이미 가져갔으면 그쪽이 제 복원 짝을 들고 있어서,
        /// 여기서 <c>current</c> 를 바꾸면 그 짝이 깨진다.
        /// </summary>
        private void RestoreEvents()
        {
            var mine = _events != null ? _events.GetComponent<EventSystem>() : null;
            // 부모 비활성화로 내 EventSystem이 먼저 해제된 경우도 복원한다.
            // 다른 화면이 이미 인수했다면 그 화면의 입력은 건드리지 않는다.
            var stillMine = mine != null && (EventSystem.current == mine || EventSystem.current == null);

            if (_events != null) { _events.SetActive(false); }

            if (_previousEvents != null && stillMine)
            {
                _previousEvents.enabled = _previousEnabled;
                if (_previousEnabled && _previousEvents.isActiveAndEnabled)
                {
                    EventSystem.current = _previousEvents;
                    _previousEvents.SetSelectedGameObject(_previousSelection);
                }
            }

            _previousEvents = null;
            _previousSelection = null;
        }

        /// <summary>
        /// 관전에 들어오면 <b>「다음 ▶」에 포커스를 준다</b> (2026-09-21 사용자 결정).
        /// 관전 화면에서 할 수 있는 일이 대상 넘기기뿐이라 키보드로 바로 닿게 한다.
        ///
        /// <para>
        /// <b>대상이 늦게 와도 잡는다.</b> 진입 시점에는 아직 대상이 없어 버튼이 꺼져 있을 수 있다.
        /// 그래서 명부가 바뀔 때마다(<c>Changed</c>) 다시 본다. <b>이미 무언가 선택돼 있으면
        /// 건드리지 않는다</b> — 「이전 ◀」을 고른 사용자의 선택을 빼앗지 않기 위해서다.
        /// </para>
        ///
        /// <para>
        /// <b>내 EventSystem 이 현재일 때만 움직인다.</b> ESC 메뉴가 열려 있는 동안에는 그쪽이
        /// <c>current</c> 라, 여기서 선택을 바꾸면 메뉴의 포커스를 관전 버튼으로 끌어간다.
        /// </para>
        /// </summary>
        private void ApplyFocus()
        {
            if (_events == null || !_events.activeSelf) { return; }

            var system = _events.GetComponent<EventSystem>();
            if (system == null || EventSystem.current != system) { return; }
            if (system.currentSelectedGameObject != null) { return; }

            var next = View != null ? View.NextButton : null;
            if (next == null || !next.interactable) { return; }

            system.SetSelectedGameObject(next.gameObject);
        }
    }
}
