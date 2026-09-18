using GetOut.Core;

namespace GetOut.UI
{
    /// <summary>
    /// 채널별 기본 음량. <b>UI 가 임시로 들고 있는 값이다</b>(2026-09-17 Player/Sound 수신).
    ///
    /// <para>
    /// 근거도 같이 받았다 — <c>Sfx</c> 는 발소리·함정·타격 같은 <b>게임플레이 정보를 나르므로 1.0 이 기준</b>이고,
    /// <c>Bgm</c> 은 그보다 낮아야 그 소리들이 묻히지 않는다. <c>Master</c> 0.8 은 사용자가 올릴 여지를 남긴 값이다.
    /// </para>
    ///
    /// <para>
    /// <b>API 로 옮길 자리가 이미 정해져 있다.</b> 공급자가 <c>IVolumeControl.GetDefault(VolumeChannel)</c> 같은 것을
    /// 나중에 추가하겠다고 했고, <b>알파 범위는 아니다.</b> 그때 이 클래스를 지우고 그쪽을 부른다 —
    /// <b>저장 형식은 바뀌지 않는다</b>(채널 이름을 키로 쓰기 때문이다).
    /// </para>
    ///
    /// <para>
    /// <b>추정이 아니라 수신값이다.</b> <see cref="SafeDialRules"/> 의 폴백과 성격이 다르다 —
    /// 저쪽은 「공급될 때까지의 추정」이고 여기는 「공급자가 정해 준 값을 아직 API 로만 못 받는 것」이다.
    /// </para>
    /// </summary>
    public static class VolumeDefaults
    {
        public const float Master = .8f;
        public const float Sfx = 1f;
        public const float Bgm = .6f;

        /// <summary>채널의 기본값. 모르는 채널은 <c>Master</c> 기준으로 답하지 않고 1 을 준다.</summary>
        public static float For(VolumeChannel channel)
        {
            switch (channel)
            {
                case VolumeChannel.Master: return Master;
                case VolumeChannel.Sfx: return Sfx;
                case VolumeChannel.Bgm: return Bgm;
                // 채널이 늘면 여기서 걸린다. 1 은 「줄이지 않음」이라 소리가 사라지는 쪽으로 틀리지 않는다.
                default: return 1f;
            }
        }
    }
}
