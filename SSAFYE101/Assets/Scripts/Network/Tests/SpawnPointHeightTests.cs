using NUnit.Framework;
using UnityEditor;
using System.Text.RegularExpressions;
using UnityEngine;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 스폰 지점이 <b>실제 플레이어 캡슐</b>에서 높이를 유도하는지 본다.
    ///
    /// <para>
    /// <b>전에는 상수를 프리팹과 대조했다.</b> 그 상수가 형상의 사본이었기 때문이다.
    /// 사본을 없애면서 대조할 것이 바뀌었다 — <b>지금 잠그는 것은 유도식과
    /// 원본을 읽을 수 있다는 사실</b>이다 (S15P21E101-457).
    /// </para>
    ///
    /// <para>
    /// <b>값 자체는 단언하지 않는다.</b> 「1 이어야 한다」를 적으면 그것이 새 사본이 되고,
    /// 프리팹이 브랜치마다 다를 때 다시 같은 자리로 돌아온다. 실제로 통합본은 0,
    /// 이 모듈은 1 이던 시기가 있었다.
    /// </para>
    ///
    /// <para>
    /// <b>눈으로 재려다 옮겨왔다.</b> 씬 창에서 기즈모와 캡슐 바닥을 겹쳐 보는
    /// 방식으로 확인하려 했는데, 화면 해상도로 0.5m 를 판정하는 것이 되어
    /// 근거가 되지 못했다. 숫자로 재는 자리가 여기다 (S15P21E101-294).
    /// </para>
    /// </summary>
    public class SpawnPointHeightTests
    {
        /// <summary>
        /// 유도식 표. <b>순수 함수라 손으로 그린 표가 그대로 회귀 검사가 된다.</b>
        ///
        /// <para>
        /// ★ <b>두 프리팹 값이 한 표 안에 있다</b> — 중심 0(이 모듈의 옛 값)과
        /// 중심 1(통합본 값). 어느 쪽이 와도 유도가 서는 것을 이 두 줄이 말한다.
        /// </para>
        /// </summary>
        [TestCase(2f, 0f, 1f, TestName = "피벗이_캡슐_가운데면_절반만큼_띄운다")]
        [TestCase(2f, 1f, 0f, TestName = "피벗이_발바닥이면_띄우지_않는다")]
        [TestCase(1.8f, 0.9f, 0f, TestName = "키가_줄어도_피벗이_발바닥이면_0이다")]
        [TestCase(2f, 0.5f, 0.5f, TestName = "중심이_중간이면_그만큼만_띄운다")]
        public void 유도식_표(float capsuleHeight, float capsuleCenterY, float expected)
        {
            Assert.That(
                PlayerSpawnPoint.PivotHeightFrom(capsuleHeight, capsuleCenterY),
                Is.EqualTo(expected).Within(0.0001f));
        }

        /// <summary>
        /// 기즈모가 그리는 세 값의 표. <b>씬 창의 그림은 눈으로만 보이는 값이라,
        /// 식을 밖으로 빼서 여기서 잠근다</b> (S15P21E101-457).
        ///
        /// <para>
        /// 넷째 줄이 <b>캡슐이 폭보다 낮은 경우</b>다 — 두 반구 중심이 서로를 지나치지
        /// 않도록 가운데로 모은다.
        /// </para>
        /// </summary>
        [TestCase(2f, 0f, 0.5f, -1f, 1f, 0.5f, TestName = "피벗이_가운데면_발과_머리가_아래위로_갈린다")]
        [TestCase(2f, 1f, 0.5f, 0f, 2f, 0.5f, TestName = "피벗이_발바닥이면_발이_지점에_온다")]
        [TestCase(1f, 0.5f, 0.5f, 0f, 1f, 0.5f, TestName = "높이가_지름과_같으면_반구가_딱_맞는다")]
        [TestCase(0.8f, 0.4f, 0.5f, 0f, 0.8f, 0.4f, TestName = "폭보다_낮으면_반구를_가운데로_모은다")]
        public void 기즈모_유도_표(
            float capsuleHeight,
            float capsuleCenterY,
            float radius,
            float expectedFeet,
            float expectedHead,
            float expectedCap)
        {
            PlayerSpawnPoint.GizmoSpanFrom(
                capsuleHeight, capsuleCenterY, radius,
                out var feetOffset, out var headOffset, out var capOffset);

            Assert.That(feetOffset, Is.EqualTo(expectedFeet).Within(0.0001f), "발바닥");
            Assert.That(headOffset, Is.EqualTo(expectedHead).Within(0.0001f), "머리");
            Assert.That(capOffset, Is.EqualTo(expectedCap).Within(0.0001f), "반구 중심");
        }

        /// <summary>
        /// <b>발과 머리가 한 점이 되면 안 된다.</b> 옛 기즈모는 피벗 위아래로 같은 거리를
        /// 그려서, 피벗이 발바닥인 캡슐에서 그 둘이 겹쳤다 — 몸통이 사라진 그림이 된다.
        /// </summary>
        [Test]
        public void 지금_프리팹에서_발과_머리가_겹치지_않는다()
        {
            Assert.That(
                PlayerSpawnPoint.TryReadAvatarShape(out var height, out var centerY, out var radius),
                Is.True,
                "형상을 못 읽어 이 조건을 잴 수 없습니다.");

            PlayerSpawnPoint.GizmoSpanFrom(height, centerY, radius, out var feet, out var head, out _);

            Assert.That(
                head - feet,
                Is.EqualTo(height).Within(0.0001f),
                $"기즈모가 그리는 몸 길이({head - feet})가 캡슐 높이({height})와 다릅니다.");
        }

        /// <summary>
        /// 원본을 읽을 수 있는가. <b>못 읽으면 기즈모가 아무 형상도 못 그린다</b> —
        /// 그때 조용히 넘어가면 지점을 놓는 사람이 그 사실을 모른다.
        /// </summary>
        [Test]
        public void 캡슐_프리팹에서_형상을_읽는다()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerSpawnPoint.AvatarPrefabPath);

            Assert.That(
                prefab,
                Is.Not.Null,
                $"플레이어 캡슐 프리팹을 {PlayerSpawnPoint.AvatarPrefabPath} 에서 못 찾았습니다. " +
                $"옮겨졌으면 {nameof(PlayerSpawnPoint)}.{nameof(PlayerSpawnPoint.AvatarPrefabPath)} 를 고치십시오. " +
                "기즈모와 이 테스트가 같은 경로를 씁니다.");

            // 루트가 아니라 자식까지 본다 — 읽는 코드가 그렇게 읽는다.
            // 한쪽만 루트로 보면 컨트롤러가 내려가는 날 이 검사가 먼저 빨개져서,
            // 실제로는 멀쩡한 것을 결함으로 읽게 된다.
            // CC 아바타면 CharacterController, KCC 아바타(feat/kcc-trial)면 KCC 컴포넌트 — 둘 중 하나는 있어야
            // TryReadAvatarShape 가 읽을 것이 있다. 이름으로 보는 이유는 이 테스트 어셈블리가 KCC 를 참조하지 않아서다.
            bool hasController = prefab.GetComponentInChildren<CharacterController>() != null;
            bool hasKcc = false;
            foreach (var component in prefab.GetComponentsInChildren<Component>(true))
            {
                if (component != null && component.GetType().Name == "KCC") { hasKcc = true; break; }
            }
            Assert.That(
                hasController || hasKcc,
                Is.True,
                $"{PlayerSpawnPoint.AvatarPrefabPath} 에 CharacterController 도 KCC 도 없습니다. " +
                "다른 컴포넌트로 바뀌었으면 형상을 그쪽에서 읽도록 " +
                $"{nameof(PlayerSpawnPoint.TryReadAvatarShape)} 를 고쳐야 합니다.");

            Assert.That(
                prefab.transform.localScale,
                Is.EqualTo(Vector3.one),
                "루트 스케일이 1 이 아니면 콜라이더 높이가 그대로 월드 높이가 아닙니다. " +
                "유도식이 스케일을 보지 않으므로 기즈모가 실제보다 크거나 작게 그려집니다.");

            Assert.That(
                PlayerSpawnPoint.TryReadAvatarShape(out var height, out _, out var radius),
                Is.True,
                "형상 읽기가 실패했습니다. 위 셋이 통과했다면 읽는 경로가 다른 곳을 봅니다.");

            Assert.That(height, Is.GreaterThan(0f), "캡슐 높이가 0 이면 기즈모가 선 하나가 됩니다.");
            Assert.That(radius, Is.GreaterThan(0f), "캡슐 반지름이 0 이면 발바닥 십자가 점이 됩니다.");
        }

        /// <summary>
        /// 기즈모가 캡슐 모양을 유지할 수 있는 조건. <b>반지름이 캡슐 높이의 절반을 넘으면</b>
        /// 두 반구 중심이 서로를 지나쳐 위아래가 뒤집히는 자리라, 그리는 쪽은 가운데로
        /// 모아 막고 조건 자체는 여기서 잡는다.
        ///
        /// <para>
        /// <b>전에는 「반지름 ≤ 피벗 높이」였다.</b> 피벗이 발바닥이 되면 피벗 높이가 0 이라
        /// 그 비교는 언제나 거짓이 된다 — 뜻이 없어져서 다시 썼다 (S15P21E101-457).
        /// </para>
        /// </summary>
        [Test]
        public void 반지름이_캡슐_높이의_절반을_넘지_않는다()
        {
            Assert.That(
                PlayerSpawnPoint.TryReadAvatarShape(out var height, out _, out var radius),
                Is.True,
                "형상을 못 읽어 이 조건을 잴 수 없습니다.");

            Assert.That(
                radius,
                Is.LessThanOrEqualTo(height * 0.5f),
                $"캡슐 반지름({radius})이 높이({height})의 절반보다 큽니다. " +
                "아바타가 폭보다 낮다는 뜻이고, 기즈모는 두 반구를 겹쳐 공 하나로 그립니다 — " +
                "몸통 윤곽이 캡슐로 안 보이므로 그리는 방식을 다시 정해야 합니다.");
        }

        /// <summary>
        /// 인스펙터 머리글에 <b>숫자가 없는지</b> 본다.
        ///
        /// <para>
        /// ★ <b>전과 뒤집혔다.</b> 전에는 머리글의 숫자가 상수와 같은지 봤다.
        /// 사본을 없앤 뒤로는 <b>머리글에 숫자를 두는 것 자체가 결함</b>이다 —
        /// 프리팹이 바뀌면 그 문구가 조용히 거짓이 되고, <b>놓는 사람이 읽는 유일한
        /// 안내가 그것</b>이다 (S15P21E101-294 · 457).
        /// </para>
        /// </summary>
        [Test]
        public void 인스펙터_머리글에_높이_숫자가_없다()
        {
            var field = typeof(PlayerSpawnPoint).GetField(
                "role",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            Assert.That(
                field,
                Is.Not.Null,
                "머리글이 붙어 있던 role 필드를 못 찾았습니다. 이름이 바뀌었으면 " +
                "[Header] 가 어느 필드 위에 있는지 확인하고 이 테스트의 필드 이름을 고치십시오.");

            var header = (HeaderAttribute)System.Attribute.GetCustomAttribute(field, typeof(HeaderAttribute));

            Assert.That(
                header,
                Is.Not.Null,
                "role 필드 위에 [Header] 가 없습니다. 인스펙터에서 배치 규약이 사라졌습니다 — " +
                "놓는 사람이 이 규약을 만나는 자리가 그것뿐입니다.");

            var tokens = Regex.Matches(header.header, @"\d+(?:\.\d+)?\s*m\b");

            Assert.That(
                tokens.Count,
                Is.EqualTo(0),
                $"머리글에 「숫자+m」 이 있습니다: «{header.header}». " +
                "높이는 프리팹에서 유도하므로 문구에 적으면 브랜치마다 거짓이 됩니다. " +
                "숫자 없이 규약만 적으십시오.");
        }
    }
}
