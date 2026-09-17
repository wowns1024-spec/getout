namespace GetOut.Core
{
    /// UI ↔ Sound 볼륨 계약 (-390). 값은 0~1 슬라이더 값 — dB 변환은 Sound 안에서만 한다.
    /// 도달 경로는 LocalSoundControl.TryGet(sceneHandle, out control) — FindObjectOfType 금지(-91).
    public interface IVolumeControl
    {
        /// 범위 밖 값은 클램프하고 applied로 알린다. false = 믹서 미배선 또는 파라미터 이름 불일치.
        bool TrySetVolume(VolumeChannel channel, float value01, out float applied);

        /// false = 조회 불가(믹서 미배선·파라미터 없음). 그때 value01은 0 — 슬라이더가 바닥에 있어 이상이 눈에 띈다.
        bool TryGetVolume(VolumeChannel channel, out float value01);
    }
}