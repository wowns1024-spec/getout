using GetOut.Core;
using NUnit.Framework;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public class PlayerLookCalculatorTests
{
    [Test]
    public void Yaw_wrap_음수_큰_값이_범위로_돌아오는가()
    {
        //준비
        LookState current = new LookState(0f,0f);
        LookIntent intent = new LookIntent(-400f,0f);
        float sensitivity = 1f;

        //실행
        LookState Next=PlayerLookCalculator.Apply(current, intent, sensitivity, -90f, 90f,false);

        //검증
        Assert.AreEqual(320f, Next.Yaw, 0.001f);
    }

    [Test]
    public void pitch_clamp_상한_Max_Pitch를_넘지_않는가()
    {
        //준비
        LookState current = new LookState(0f, 0f);
        LookIntent intent = new LookIntent(0f, 100f);
        float sensitivity = 1f;

        //실행
        LookState Next = PlayerLookCalculator.Apply(current, intent, sensitivity, -90f, 90f, false);

        //검증
        Assert.AreEqual(-90f, Next.Pitch, 0.001f);
    }

    [Test]
    public void pitch_clamp_하한_Min_Pitch를_넘지_않는가()
    {
        //준비
        LookState current = new LookState(0f, 0f);
        LookIntent intent = new LookIntent(0f, -100f);
        float sensitivity = 1f;

        //실행
        LookState Next = PlayerLookCalculator.Apply(current, intent, sensitivity, -90f, 90f, false);

        //검증
        Assert.AreEqual(90f, Next.Pitch, 0.001f);
    }

    [Test]
    public void pitch_부호_마우스_Y양수일때_pitch가_감소하는가()
    {
        //준비
        LookState current = new LookState(0f, 0f);
        LookIntent intent = new LookIntent(0f, 30f);
        float sensitivity = 1f;

        //실행
        LookState Next = PlayerLookCalculator.Apply(current, intent, sensitivity, -90f, 90f, false);

        //검증
        Assert.AreEqual(-30f, Next.Pitch, 0.001f);
    }

    [Test]
    public void 감도_2배에서_변화량이_2배인가()
    {
        //준비
        LookState current = new LookState(0f, 0f);
        LookIntent intent = new LookIntent(10f, 30f);
        float sensitivity = 2f;

        //실행
        LookState Next = PlayerLookCalculator.Apply(current, intent, sensitivity, -90f, 90f, false);

        //검증
        Assert.AreEqual(20f, Next.Yaw, 0.001f);

        Assert.AreEqual(-60f, Next.Pitch, 0.001f);
    }

    // TODO: 시점_차단시_회전이_적용되지_않는다
    //   current = new LookState(10f, 90f), intent = new LookIntent(50f, 50f), lookBlocked = true
    //   기대: Pitch 10, Yaw 90 그대로 (초기화되어 0이 되지 않는지도 함께 확인)
    [Test]
    public void 시점_차단시_회전이_적용되지_않는다()
    {
        LookState current = new LookState(10f, 90f);
        LookIntent intent = new LookIntent(50f, 50f);
        float sensitivity = 2f;

        LookState next = PlayerLookCalculator.Apply(current, intent, sensitivity, -90f, 90f, true);

        Assert.AreEqual(current.Pitch, next.Pitch);
        Assert.AreEqual(current.Yaw, next.Yaw);
    }
}