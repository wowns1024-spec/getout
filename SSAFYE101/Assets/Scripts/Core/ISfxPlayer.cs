namespace GetOut.Core
{
    /// 3D 효과음 재생 통로 (-477). SoundManager가 구현하고 아바타가 소비한다.
    /// IVolumeControl(설정 UI용)과 분리한 이유: 소비자가 다르고, 볼륨 API에 재생 메서드를 섞으면
    /// UI가 소리를 낼 수 있게 된다.
    public interface ISfxPlayer
    {
        void Play3D(UnityEngine.AudioClip clip, UnityEngine.Vector3 position);
    }
}
