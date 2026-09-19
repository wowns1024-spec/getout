using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>
    /// Selectable 하나에 붙어 Hover·키보드 Focus·클릭·Submit 을 UI 효과음으로 바꾼다(S15P21E101-511).
    ///
    /// <para>
    /// <b>같은 GameObject 의 Button 과 나란히 이벤트를 받는다.</b> uGUI 는 한 GameObject 의 모든 핸들러를 실행하므로
    /// Button 이 <c>interactable=false</c> 로 <c>onClick</c> 을 막아도 이 훅에는 클릭이 도착한다 — 그래서 Disabled 소리를
    /// uGUI 를 고치지 않고 낼 수 있다. 판정은 <see cref="Selectable.IsInteractable"/> 을 그대로 읽는다.
    /// </para>
    ///
    /// <para>
    /// <b>Focus 소리는 방향키·Tab 이동에서만 난다.</b> 모달이 열리며 코드가 취소 버튼에 초점을 주는 경우(<c>SetSelectedGameObject</c>)는
    /// 사용자가 한 일이 아니므로 조용하다. Tab 이동은 컨트롤러가 직접 <see cref="UiSfxPlayer.Play"/> 를 부른다.
    /// </para>
    /// </summary>
    public sealed class UiSfxButtonHook : MonoBehaviour,
        IPointerEnterHandler, IPointerClickHandler, ISubmitHandler, ISelectHandler
    {
        [SerializeField] private Selectable target;

        /// <summary>뒤로·취소 계열. 활성 클릭에 Click 대신 Back 을 낸다.</summary>
        public bool Back;

        /// <summary>활성 클릭 소리를 내지 않는다 — 콜백이 상태 전이 뒤에 직접 낸다(SettingsBack→HandleBack). Disabled 소리는 그대로.</summary>
        public bool Silent;

        public static UiSfxButtonHook Attach(Selectable selectable, bool back = false)
        {
            var hook = selectable.GetComponent<UiSfxButtonHook>();
            if (hook == null) hook = selectable.gameObject.AddComponent<UiSfxButtonHook>();
            hook.target = selectable;
            hook.Back = back;
            return hook;
        }

        public static void MarkBack(Selectable selectable) => Attach(selectable, true);

        public static void MarkSilent(Selectable selectable) => Attach(selectable).Silent = true;

        private bool Interactable => target != null && target.IsActive() && target.IsInteractable();

        private void Awake() { if (target == null) target = GetComponent<Selectable>(); }

        public void OnPointerEnter(PointerEventData eventData) => UiSfxPlayer.Play(UiSfxCues.ForFocus(Interactable));

        public void OnSelect(BaseEventData eventData)
        {
            // AxisEventData = 방향키·스틱 Navigation. 포인터 선택과 코드 선택은 여기서 울리지 않는다.
            if (eventData is AxisEventData) UiSfxPlayer.Play(UiSfxCues.ForFocus(Interactable));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            UiSfxPlayer.Play(UiSfxCues.ForActivate(Interactable, Back, Silent));
        }

        public void OnSubmit(BaseEventData eventData) => UiSfxPlayer.Play(UiSfxCues.ForActivate(Interactable, Back, Silent));
    }
}
