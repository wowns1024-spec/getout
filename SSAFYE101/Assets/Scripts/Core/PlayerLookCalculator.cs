
using UnityEngine;
using System;

namespace GetOut.Core
{
    // 시점 회전의 "현재 상태".
    // readonly struct인 이유: 값이 바뀌면 새 인스턴스를 만들어 반환한다.
    // 기존 인스턴스를 수정하지 않으므로 리시뮬레이션에서 같은 입력이면 항상 같은 결과.
    public readonly struct LookState
    {
        public readonly float Pitch;// pitch 필드 (위아래 각도, 단위는 도)
        public readonly float Yaw;// yaw 필드 (좌우 각도, 단위는 도)

        //생성자 — 두 값을 받아 필드에 대입
        public LookState(float pitch, float yaw)
        {
            Pitch = pitch;
            Yaw = yaw;
        }

    }

    // 이번 프레임에 들어온 "회전 요청".
    // 아직 감도가 곱해지지 않은 raw 마우스 델타를 담는다.
    public readonly struct LookIntent
    {
        public readonly float LookX; //마우스 X 델타 필드 (좌우 → yaw로 간다)
        public readonly float LookY;// 마우스 Y 델타 필드 (위아래 → pitch로 간다)

        // public 생성자
        public LookIntent(float lookX, float lookY)
        {
            LookX = lookX;
            LookY = lookY;
        }
    }

    // 시점 회전 계산 전담. 순수 함수만 담는다.
    // static class인 이유: 상태를 전혀 갖지 않으므로 인스턴스를 만들 필요가 없다.
    public static class PlayerLookCalculator
    {
        // 현재 상태 + 이번 프레임 입력 → 새로운 상태
        public static LookState Apply(
            LookState current,
            LookIntent intent,
            float sensitivity,
            float minPitch,
            float maxPitch,
            bool lookBlocked    // 신규 — true면 회전 입력 무효 (수면)
            )
        {
            //       GAME_RULES: 수면만 카메라 차단, 테이저는 회전 허용 (-199)
            if (lookBlocked) intent = default;
            // yaw 계산
            float yaw = current.Yaw + (intent.LookX * sensitivity);//   현재 Yaw에 (마우스 X 델타 × 감도)를 더한다.
            //   좌우는 부호를 뒤집을 필요가 없다.

            // pitch 계산
            float pitch = current.Pitch - (intent.LookY * sensitivity);//   현재 Pitch에서 (마우스 Y 델타 × 감도)를 뺀다.
            //   아까 얘기한 부호 반전.

            // pitch를 minPitch ~ maxPitch 범위로 clamp
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);//   Mathf.Clamp 사용

            // yaw를 0~360 범위로 wrap
            //   힌트: yaw % 360f 을 쓰면 음수일 때 음수가 나온다.
            //         (-5f % 360f 은 355가 아니라 -5)
            //         355를 만들려면 한 단계가 더 필요하다. 생각해볼 것.
            yaw = ((yaw % 360f) + 360f) % 360f;
            // 새 LookState를 만들어 반환
            return new LookState(pitch, yaw);
        }
    }
}