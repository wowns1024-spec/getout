using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// <see cref="PlayerSpawnPoint.PivotHeight"/> 가 <b>실제 플레이어 캡슐</b>과 맞는지 본다.
    ///
    /// <para>
    /// <b>왜 프리팹을 직접 읽나.</b> 이 값은 Player 소유 프리팹의 형상에서 유도된
    /// 사본이다. 그쪽이 캡슐 크기를 바꾸면 이 값이 조용히 틀려지고,
    /// <b>기즈모가 거짓 발바닥을 그린다</b> — 경고도 예외도 나지 않는다.
    /// 「바꾸는 쪽에서 알려준다」는 약속에 기대지 않으려고 여기서 대조한다
    /// (S15P21E101-294).
    /// </para>
    ///
    /// <para>
    /// <b>이 테스트가 깨지면 프리팹이 아니라 이 상수를 고친다.</b> 캡슐 크기는
    /// 게임플레이 결정이고 Player 몫이다. 여기는 그 결정을 따라가는 쪽이다.
    /// </para>
    ///
    /// <para>
    /// <b>눈으로 재려다 옮겨왔다.</b> 씬 창에서 기즈모와 캡슐 바닥을 겹쳐 보는
    /// 방식으로 확인하려 했는데, 화면 해상도로 0.5m 를 판정하는 것이 되어
    /// 근거가 되지 못했다. 숫자로 재는 자리가 여기다.
    /// </para>
    /// </summary>
    public class SpawnPointHeightTests
    {
        /// <summary>
        /// Player 소유 프리팹이라 경로가 바뀔 수 있다. 못 찾으면 그것도 알려야 한다 —
        /// 조용히 통과하면 이 대조가 사라진 것을 아무도 모른다.
        /// </summary>
        private const string CapsulePrefabPath = "Assets/Scripts/Player/Capsule.prefab";

        [Test]
        public void 캡슐_형상이_스폰_지점_높이_전제와_맞는다()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CapsulePrefabPath);

            Assert.That(
                prefab,
                Is.Not.Null,
                $"플레이어 캡슐 프리팹을 {CapsulePrefabPath} 에서 못 찾았습니다. " +
                "옮겨졌으면 이 경로를 고치고, 그 프리팹의 캡슐 높이·중심을 다시 확인하십시오. " +
                $"{nameof(PlayerSpawnPoint)}.{nameof(PlayerSpawnPoint.PivotHeight)} 가 그 형상에서 나온 값입니다.");

            var controller = prefab.GetComponent<CharacterController>();

            Assert.That(
                controller,
                Is.Not.Null,
                $"{CapsulePrefabPath} 루트에 CharacterController 가 없습니다. " +
                "다른 컴포넌트로 바뀌었으면 높이 전제를 그쪽에서 다시 유도해야 합니다.");

            // 피벗이 캡슐 가운데라는 것이 이 셋으로 성립한다.
            // 하나라도 깨지면 발바닥 = 피벗 - PivotHeight 가 거짓이 된다.
            Assert.That(
                controller.center,
                Is.EqualTo(Vector3.zero),
                "캡슐 중심이 0 이 아니면 피벗이 가운데가 아닙니다. " +
                $"{nameof(PlayerSpawnPoint.PivotHeight)} 의 유도가 깨집니다.");

            Assert.That(
                prefab.transform.localScale,
                Is.EqualTo(Vector3.one),
                "루트 스케일이 1 이 아니면 콜라이더 높이가 그대로 월드 높이가 아닙니다.");

            Assert.That(
                controller.height * 0.5f,
                Is.EqualTo(PlayerSpawnPoint.PivotHeight).Within(0.0001f),
                $"캡슐 높이 {controller.height} 의 절반과 " +
                $"{nameof(PlayerSpawnPoint.PivotHeight)}({PlayerSpawnPoint.PivotHeight}) 가 다릅니다. " +
                "프리팹이 아니라 이 상수를 고치십시오. 기즈모는 상수를 쓰므로 같이 따라오지만 " +
                "인스펙터 머리글 문구는 문자열이라 손으로 고쳐야 합니다 — 아래 테스트가 그것을 잡습니다.");
        }

        /// <summary>
        /// 인스펙터 머리글에 적힌 숫자가 실제 상수와 같은지 본다.
        ///
        /// <para>
        /// <b><c>[Header]</c> 는 상수 보간을 못 받는다.</b> 문자열 리터럴이라
        /// <see cref="PlayerSpawnPoint.PivotHeight"/> 를 고쳐도 문구는 그대로 남는다.
        /// <b>그러면 놓는 사람이 읽는 유일한 안내가 거짓이 된다</b> — 코드는 맞는데
        /// 화면만 틀리는 상태라 제일 잡기 어렵다 (S15P21E101-294).
        /// </para>
        /// </summary>
        [Test]
        public void 인스펙터_머리글_숫자가_상수와_같다()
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
                "role 필드 위에 [Header] 가 없습니다. 인스펙터에서 높이 규약이 사라졌습니다 — " +
                "놓는 사람이 이 규약을 만나는 자리가 그것뿐입니다.");

            var expected = $"{PlayerSpawnPoint.PivotHeight:0.###}m";

            Assert.That(
                header.header,
                Does.Contain(expected),
                $"머리글 문구에 «{expected}» 가 없습니다: «{header.header}». " +
                $"{nameof(PlayerSpawnPoint.PivotHeight)} 를 고쳤으면 문구도 같이 고치십시오.");
        }
    }
}
