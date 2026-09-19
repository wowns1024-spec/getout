using System.Linq;
using GetOut.Network;
using GetOut.UI;
using NUnit.Framework;

namespace GetOut.Tests
{
    /// <summary>
    /// 로비 함정 목록의 <b>모든</b> 종류에 아이콘이 있는가.
    ///
    /// <para>
    /// <b>바운스가 이 검사 없이 들어왔다.</b> Interaction 이 카탈로그에 일곱 번째를 더했는데
    /// UI 의 아이콘 표는 여섯에 머물러, 로비에서는 글자 대체로 인게임에서는 물음표로 떴다.
    /// 깨지지 않으니 아무도 몰랐다 — <b>조용히 어긋나는 종류의 구멍이라 검사가 필요하다.</b>
    /// </para>
    /// </summary>
    public sealed class TrapIconCoverageTests
    {
        [Test]
        public void 카탈로그의_모든_함정에_아이콘이_있다()
        {
            string[] missing = new LobbyLoadoutCatalog().Traps
                .Select(trap => trap.TrapId)
                .Where(id => LobbyUiResources.LoadTrapIcon(id) == null)
                .ToArray();

            Assert.IsEmpty(missing,
                "아이콘이 없는 함정: " + string.Join(", ", missing) +
                " — LobbyUiResources.LoadTrapIcon 에 추가하고 TrapModelIconBake 로 구울 것");
        }
    }
}
