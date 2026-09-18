using GetOut.Interaction;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>
    /// 개인 상태 화면 한 벌을 들고 공급을 잇는다(B4a).
    ///
    /// <para>
    /// <b>공급이 서기 전에는 화면을 만들지 않는다.</b> 아바타가 없는 동안(로비·스폰 전·오프라인 검사)에는
    /// 알약도 VFX 도 있을 이유가 없고, 미리 만들어 두면 <b>실데이터 없이 화면이 존재하는 상태</b>가 된다.
    /// 놓칠 알림도 없다 — 피드는 폴링이라 늦게 붙어도 현재 값을 그대로 읽는다.
    /// </para>
    ///
    /// <para>
    /// <b>구조 프롬프트는 만들지 않고 넘겨받는다.</b> 만드는 쪽은 <see cref="InteractionPromptRuntime"/>
    /// 하나다. 둘 다 만들면 화면에 두 개가 된다 — 잠그는 쪽만 이쪽이다.
    /// </para>
    /// </summary>
    public sealed class PersonalStatusRuntime : MonoBehaviour
    {
        private NetworkPersonalStatusSource _source;
        private StringTable _ko, _en;
        private bool _rescueAttached;

        public PersonalStatusHudView View { get; private set; }

        private void Awake()
        {
            _ko = Resources.Load<StringTable>(PersonalStatusTextKeys.KoTable);
            _en = Resources.Load<StringTable>(PersonalStatusTextKeys.EnTable);
            UiLanguage.Initialize();
        }

        private void Update()
        {
            if (View == null)
            {
                if (!ActorStatusFeed.Get(gameObject.scene.handle).IsReady) { return; }
                Create();
            }

            AttachRescue();
            _source.Tick();
        }

        private void Create()
        {
            _source = new NetworkPersonalStatusSource(gameObject.scene.handle);
            View = gameObject.AddComponent<PersonalStatusHudView>();
            UiLanguage.Changed += OnLanguage;
            ApplyCopy();
            View.Bind(_source);
        }

        /// <summary>
        /// 상호작용 HUD 가 이미 서 있으면 그 구조 프롬프트를 받아 잠금을 건다.
        /// <b>아직 없으면 다음 틱에 다시 본다</b> — 설치 순서를 서로 알지 않는다.
        /// </summary>
        private void AttachRescue()
        {
            if (_rescueAttached) { return; }
            foreach (var prompt in FindObjectsByType<InteractionPromptRuntime>(FindObjectsSortMode.None))
            {
                if (prompt.gameObject.scene.handle != gameObject.scene.handle || prompt.Rescue == null) { continue; }
                View.AttachRescue(prompt.Rescue);
                _rescueAttached = true;
                return;
            }
        }

        /// <summary>언어가 아직 안 섰으면 한국어 표를 쓴다. 빈 표를 물리지 않는다.</summary>
        private void ApplyCopy() => _source?.SetCopy(UiLanguage.IsKorean || !UiLanguage.IsReady ? _ko : _en);

        private void OnLanguage(bool korean) => ApplyCopy();

        private void OnDestroy()
        {
            UiLanguage.Changed -= OnLanguage;
            if (View != null) { View.Bind(null); }
        }
    }
}
