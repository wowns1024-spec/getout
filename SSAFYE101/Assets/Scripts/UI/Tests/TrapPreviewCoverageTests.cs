using System;
using System.Linq;
using GetOut.Interaction;
using GetOut.Network;
using GetOut.UI;
using NUnit.Framework;
using UnityEngine;

namespace GetOut.Tests
{
    /// <summary>
    /// 로비 함정 목록의 <b>모든</b> 종류에 설치 미리보기 고스트가 있는가.
    ///
    /// <para>
    /// <b>바운스가 이 검사 없이 들어왔다.</b> 아이콘·이름은 붙었는데 미리보기 카탈로그를
    /// 굽는 목록(<c>TrapPreviewBindingCheck</c>)은 여섯에 머물러, 바운스 패드를 설치할 때
    /// 실제 모델 대신 임시 원반이 떴다. <see cref="TrapIconCoverageTests"/> 와 같은 종류의
    /// 조용히 어긋나는 구멍이라 아이콘과 짝을 이루는 가드가 필요하다.
    /// </para>
    /// </summary>
    public sealed class TrapPreviewCoverageTests
    {
        [Test]
        public void 카탈로그의_모든_함정에_미리보기_고스트가_있다()
        {
            var catalog = Resources.Load<TrapPreviewVisualCatalog>("UI/TrapPreviewVisualCatalog");
            Assert.IsNotNull(catalog, "미리보기 카탈로그를 못 찾음: Resources/UI/TrapPreviewVisualCatalog");

            var covered = new System.Collections.Generic.HashSet<TrapKind>(
                (catalog.Entries ?? Array.Empty<TrapPreviewVisualCatalog.Entry>())
                    .Where(entry => entry.Parts != null && entry.Parts.Length > 0)
                    .Select(entry => entry.Kind));

            string[] missing = new LobbyLoadoutCatalog().Traps
                .Select(trap => trap.TrapId)
                .Where(id => !(Enum.TryParse(id, out TrapKind kind) && covered.Contains(kind)))
                .ToArray();

            Assert.IsEmpty(missing,
                "미리보기 고스트가 없는 함정: " + string.Join(", ", missing) +
                " — TrapPreviewBindingCheck 의 굽기 목록에 추가하고 다시 구울 것");
        }
    }
}
