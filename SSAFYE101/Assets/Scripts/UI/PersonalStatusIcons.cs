using GetOut.Interaction;

namespace GetOut.UI
{
    /// <summary>
    /// 개인 상태 알약의 아이콘 한 표. <b>상태가 기본을 정하고 원인이 덮는다.</b>
    ///
    /// <para>
    /// 전에는 뷰가 상태만 보고 골랐는데, 행동 불가로 오는 길이 다섯(테이저·레고·주먹·밀가루·바운스)이라
    /// 전부 같은 전기 아이콘이 떴다. 함정 넷은 설치 바퀴가 이미 쓰는 <c>trap-*</c> 아이콘으로 갈라 준다
    /// (사용자 결정 2026-09-21) — 새 아트 없이 도둑이 아는 그림 그대로다.
    /// </para>
    ///
    /// <para>
    /// <b>덮는 것은 행동 불가일 때뿐이다.</b> 원인 칸은 상태와 따로 오므로(원인 장부는 종류가 맞을
    /// 때만 답한다) 언젠가 함정이 수면·기절을 걸면 「수면인데 아이콘은 밀가루 포대」가 된다.
    /// 상태가 그림을 정하고 원인은 그 안에서만 갈린다.
    /// </para>
    /// </summary>
    public static class PersonalStatusIcons
    {
        /// <summary>상태 이름이 정하는 기본 그림. 원인을 모를 때도 이것이다.</summary>
        public static string Resource(PersonalStatusEffect effect) => effect switch
        {
            PersonalStatusEffect.Sleep => "thief-hud-sleep",
            PersonalStatusEffect.Taser => "status-taser",
            PersonalStatusEffect.Knockdown => "thief-hud-knockdown",
            _ => "thief-hud-bound",
        };

        public static string Resource(PersonalStatusEffect effect, IncapacitationCause cause)
        {
            if (effect != PersonalStatusEffect.Taser)
            {
                return Resource(effect);
            }

            return cause switch
            {
                // 설치 바퀴·획득 HUD 가 쓰는 것과 같은 그림이다(LobbyUiResources.LoadTrapIcon).
                IncapacitationCause.TrapLego => "trap-lego-blocks-v6",
                IncapacitationCause.TrapPunch => "trap-punch-model",
                IncapacitationCause.TrapFlour => "trap-flour-model",
                IncapacitationCause.TrapBounce => "trap-bounce-model",
                // 테이저와 「모르는 함정」은 전기 그림을 쓴다 — 칸 없는 함정에 남의 그림을 붙이지 않는다.
                _ => Resource(effect),
            };
        }
    }
}
