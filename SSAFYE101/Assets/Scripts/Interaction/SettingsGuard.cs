using System;

namespace GetOut.Interaction
{
    // 설정 struct의 default 우회 방어를 한 곳에 모은다.
    //
    // readonly struct는 default 생성으로 생성자 검증을 건너뛸 수 있어, 지금까지는
    // 소비자(규칙)마다 대표 필드 하나를 골라 검사하는 코드를 복사해 왔다.
    // 대표 필드 선택이 소비자마다 갈라지면 0이 정당한 필드를 고르는 실수가 생기므로,
    // "무엇이 초기화됨인가"는 설정 struct 자신(IRuleSettings.IsInitialized)이 답하고
    // 소비자는 이 가드 하나만 부른다.
    public interface IRuleSettings
    {
        // 생성자를 거쳤으면 true. default 값이면 false가 되도록 각 struct가 정의한다.
        bool IsInitialized { get; }
    }

    public static class SettingsGuard
    {
        public static void ThrowIfDefault<T>(in T settings, string paramName)
            where T : struct, IRuleSettings
        {
            if (!settings.IsInitialized)
            {
                throw new ArgumentException("초기화되지 않은 설정(default)이다. 생성자로 만든 설정을 넘겨야 한다.", paramName);
            }
        }
    }
}
