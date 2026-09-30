using System;
using System.Collections.Generic;
using GetOut.Core;
using GetOut.Network;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>
    /// 결과 화면 한 벌(View + 제품 Source)을 들고 언어를 갈아 끼운다.
    ///
    /// <para>
    /// <b>스스로 결과를 판정하지 않는다.</b> 화면을 띄울지 말지는 전적으로
    /// <see cref="NetworkResultScreenSource"/> 의 <c>IsShown</c> 이고, 그 값은
    /// 확정 결과 조회가 성공했는지 하나로 정해진다.
    /// </para>
    /// </summary>
    public sealed class ResultScreenRuntime : MonoBehaviour
    {
        private NetworkServices _services;
        private NetworkResultScreenSource _source;
        private StringTable _ko, _en;

        // 결과 화면 전용 EventSystem 한 벌. 아래 SetEvents 주석에 왜 필요한지 적어 뒀다.
        private InputActionAsset _actions;
        private GameObject _events;
        private EventSystem _previousEvents;
        private bool _previousEnabled;
        private GameObject _previousSelection;
        private readonly List<InputActionReference> _references = new();

        /// UI 포커스를 지금 쥐고 있는가. <b>전이에서만 움직인다</b> — 매 프레임 Acquire 하지 않는다.
        private bool _focusHeld;

        public ResultScreenView View { get; private set; }

        public ResultScreenSnapshot CurrentSnapshot =>
            _source?.CurrentSnapshot ?? new ResultScreenSnapshot();

        public void Initialize(NetworkServices services)
        {
            if (_services != null) { throw new InvalidOperationException("결과 화면 중복 초기화"); }
            _services = services ?? throw new ArgumentNullException(nameof(services));

            _ko = Resources.Load<StringTable>(ResultScreenTextKeys.KoTable);
            _en = Resources.Load<StringTable>(ResultScreenTextKeys.EnTable);
            if (_ko == null || _en == null) { throw new InvalidOperationException("결과 화면 번역 테이블이 없습니다."); }

            View = gameObject.AddComponent<ResultScreenView>();
            UiLanguage.Initialize();
            if (isActiveAndEnabled) { Connect(); }
        }

        private void Connect()
        {
            if (_source != null || _services == null) { return; }
            _source = new NetworkResultScreenSource(_services);
            _source.Changed += ApplyFocus;
            UiLanguage.Changed += OnLanguage;
            ApplyCopy();
            View.Bind(_source);
            // 생성자가 이미 한 번 읽은 뒤라 첫 상태는 알림으로 오지 않는다 — 여기서 한 번 맞춘다.
            ApplyFocus();
        }

        /// <summary>
        /// 화면이 떠 있는 동안 UI 포커스를 쥔다.
        ///
        /// <para>
        /// <b>포커스를 쥐지 않으면 버튼을 누를 수 없다.</b> 커서 잠금 해제가
        /// <c>InputFocus.Changed</c> 를 타고 <c>PlayerLookController.ApplyCursor</c> 로 가는데,
        /// 그 통로가 유일하다. 화면만 그리고 포커스를 안 쥐면 조준선이 그대로 돌아가는 채로
        /// 결과창이 떠 있고 클릭이 닿지 않는다.
        /// </para>
        ///
        /// <para>
        /// <b><c>Modal</c> 이다.</b> 경기가 끝난 뒤의 전체 화면이라 이동·시점·버튼을 전부 잠근다 —
        /// 금고(<c>Panel</c>)처럼 통과시켜야 할 입력이 없다.
        /// </para>
        /// </summary>
        private void ApplyFocus()
        {
            bool shown = _source != null && _source.CurrentSnapshot.IsShown;
            if (shown == _focusHeld) { return; }
            int scene = gameObject.scene.handle;
            if (shown) { InputFocus.Acquire(scene, this, InputFocusKind.Modal); }
            else { InputFocus.Release(scene, this); }
            _focusHeld = shown;
            SetEvents(shown);
        }

        /// <summary>
        /// 화면이 떠 있는 동안 <b>이 씬에 EventSystem 을 세운다.</b>
        ///
        /// <para>
        /// 🔴 <b>포커스를 쥐는 것과 EventSystem 이 서는 것은 다른 일이다.</b>
        /// <see cref="ApplyFocus"/> 가 푸는 것은 커서뿐이고, <b>클릭을 버튼까지 나르는 것은 EventSystem 이다.</b>
        /// 없으면 화면은 멀쩡히 뜨는데 <b>어느 버튼도 눌리지 않는다</b> — 로그도 예외도 남지 않아
        /// 「반응 없음」으로만 보인다(Network 결함 보고 2026-09-17).
        /// </para>
        ///
        /// <para>
        /// <b>본게임 씬에는 EventSystem 이 없다.</b> 만드는 곳이 셋인데 —
        /// <c>LobbyUiViewFactory</c> 는 로비 UI 뿌리에 붙어 <b>씬과 함께 사라지고</b>,
        /// <c>InGameMenuRuntime</c> 와 <c>SafeMinigameRuntime</c> 는 <b>제 화면이 열린 동안만</b> 켠다.
        /// 세 씬 파일에 배치된 것도 없다. 결과 화면은 그 어느 쪽도 아니었다.
        /// </para>
        ///
        /// <para>
        /// <b>남의 것을 끄고 내 것을 켠 뒤 되돌린다.</b> 인게임 메뉴와 같은 방식이다 —
        /// 지금은 둘이 같이 뜨지 않지만(경기가 끝나면 <c>HasSeat</c> 이 false 다),
        /// <b>그 규칙이 바뀌어도 여기서 깨지지 않게</b> 이전 것을 복원한다.
        /// </para>
        /// </summary>
        private void SetEvents(bool shown)
        {
            if (!shown) { RestoreEvents(); return; }

            PrepareEvents();
            if (_events == null) { return; }

            _previousEvents = EventSystem.current;
            if (_previousEvents != null)
            {
                _previousSelection = _previousEvents.currentSelectedGameObject;
                _previousEnabled = _previousEvents.enabled;
                _previousEvents.enabled = false;
            }

            _events.SetActive(true);
            EventSystem.current = _events.GetComponent<EventSystem>();
        }

        /// <summary>
        /// 입력 액션은 인게임 메뉴가 쓰는 것을 그대로 읽는다. <b>새 에셋을 만들지 않는다</b> —
        /// 두 벌이 되면 키를 한쪽만 고치는 날이 온다.
        /// </summary>
        private void PrepareEvents()
        {
            if (_events != null) { return; }

            var json = Resources.Load<TextAsset>("UI/InGameMenuInput");
            // 여기서 던지지 않는다. 입력 에셋이 없다고 결과 화면 자체가 사라지면
            // 승패도 못 보게 된다 — 화면은 남기고 버튼만 죽는 편이 낫다.
            if (json == null) { Debug.LogError("[결과] UI 입력 에셋이 없어 버튼을 받을 수 없습니다."); return; }

            _actions = InputActionAsset.FromJson(json.text);
            _events = new GameObject("ResultScreenEvents");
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
            // Cancel 은 묶지 않는다. 결과 화면은 Esc 로 빠져나갈 곳이 없다 —
            // 확인창을 닫는 것은 화면 제 취소 버튼이다.
            module.cancel = null;
        }

        private InputActionReference Reference(string name)
        {
            var reference = InputActionReference.Create(_actions.FindAction("UI/" + name, true));
            _references.Add(reference);
            return reference;
        }

        private void RestoreEvents()
        {
            var mine = _events != null ? _events.GetComponent<EventSystem>() : null;
            // 다음 화면이 입력을 인수한 뒤에는 이전 화면의 늦은 정리가 개입하지 않는다.
            var canRestore = mine != null && (EventSystem.current == mine || EventSystem.current == null);
            if (_events != null) { _events.SetActive(false); }
            if (_previousEvents != null && canRestore)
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
        /// 언어가 아직 안 섰으면 한국어 표를 쓴다. <b>빈 표를 물리지 않는다</b> —
        /// 문구가 없으면 View 가 빈 문자열을 그리는데, 결과 화면은 그 상태로 오래 남는다.
        /// </summary>
        private void ApplyCopy() => _source?.SetCopy(UiLanguage.IsKorean || !UiLanguage.IsReady ? _ko : _en);

        private void OnLanguage(bool korean) => ApplyCopy();

        private void OnEnable() => Connect();
        private void OnDisable() => Disconnect();

        private void Disconnect()
        {
            UiLanguage.Changed -= OnLanguage;
            if (View != null) { View.Bind(null); }
            if (_source != null) { _source.Changed -= ApplyFocus; }
            _source?.Dispose();
            _source = null;
            // 화면이 사라질 때 포커스를 놓지 않으면 커서가 풀린 채로 다음 경기가 시작된다.
            if (_focusHeld)
            {
                InputFocus.Release(gameObject.scene.handle, this);
                _focusHeld = false;
            }

            // 남의 EventSystem 을 꺼 둔 채로 사라지면 다음 화면이 통째로 안 눌린다.
            RestoreEvents();
        }

        private void OnDestroy()
        {
            Disconnect();
            foreach (var reference in _references) { if (reference != null) { Destroy(reference); } }
            _references.Clear();
            _actions?.Disable();
            if (_actions != null) { Destroy(_actions); }
            _actions = null;
        }
    }
}
