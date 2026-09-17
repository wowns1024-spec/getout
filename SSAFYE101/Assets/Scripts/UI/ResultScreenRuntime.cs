using System;
using GetOut.Core;
using GetOut.Network;
using UnityEngine;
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
        }

        /// <summary>
        /// 언어가 아직 안 섰으면 한국어 표를 쓴다. <b>빈 표를 물리지 않는다</b> —
        /// 문구가 없으면 View 가 빈 문자열을 그리는데, 결과 화면은 그 상태로 오래 남는다.
        /// </summary>
        private void ApplyCopy() => _source?.SetCopy(UiLanguage.IsKorean || !UiLanguage.IsReady ? _ko : _en);

        private void OnLanguage(bool korean) => ApplyCopy();

        private void OnEnable() => Connect();
        private void OnDisable() => Disconnect();
        private void OnDestroy() => Disconnect();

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
        }
    }
}
