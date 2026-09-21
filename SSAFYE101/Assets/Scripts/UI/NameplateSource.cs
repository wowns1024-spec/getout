using System;
using System.Collections.Generic;
using GetOut.Core;
using GetOut.Network;
using UnityEngine;

namespace GetOut.UI
{
    /// <summary>
    /// 이 씬에서 머리 위에 이름을 띄울 아바타 목록을 만든다. <b>View 가 이걸 받아 그린다.</b>
    ///
    /// <para>
    /// <b>두 원천을 엮는다.</b> 자리는 <see cref="PlayerNameplates"/> 레지스트리(아바타가
    /// 등록한 머리 앵커)에서, 이름·색은 <see cref="NetworkServices.MatchParticipants"/>
    /// 명부에서 온다. 소유자(<see cref="PlayerNameplates.Anchor.OwnerEncoded"/>)가 둘을 잇는 키다.
    /// </para>
    ///
    /// <para>
    /// <b>집합만 다시 만든다 — 위치는 매 프레임이 아니다.</b> 목록(<see cref="Entries"/>)은
    /// 아바타가 스폰·디스폰하거나 명부가 도착할 때만 새로 만든다. <b>위치는 안 담는다</b> —
    /// View 가 <see cref="NameplateEntry.Head"/> 의 <c>position</c> 을 매 프레임 읽으면 된다.
    /// 그래서 <see cref="Changed"/> 도 집합이 바뀔 때만 운다.
    /// </para>
    ///
    /// <para>
    /// <b>다시 만드는 두 신호.</b> ① <see cref="PlayerNameplates.Changed"/> — 아바타 등록·해제.
    /// ② <see cref="NetworkServices.NetworkSceneLoaded"/> — 명부가 이때 만들어진다. 아바타가
    /// 명부보다 먼저 등록되면 그 사이 이름을 못 찾는데(그 항목은 조용히 빠진다),
    /// 명부가 온 뒤 한 번 더 만들어 메운다.
    /// </para>
    /// </summary>
    public sealed class NameplateSource : IDisposable
    {
        private readonly NetworkServices _services;
        private readonly int _scene;

        // 매 재생성마다 재사용하는 스크래치. 할당을 만들지 않으려고 필드에 둔다.
        private readonly List<PlayerNameplates.Anchor> _anchors = new();
        private readonly List<NameplateEntry> _entries = new();

        private bool _disposed;

        /// <summary>지금 그릴 이름표들. View 가 이 순서대로 라벨을 맞춘다.</summary>
        public IReadOnlyList<NameplateEntry> Entries => _entries;

        /// <summary>목록이 다시 만들어졌다(집합·이름·색 변화). 위치 변화로는 울지 않는다.</summary>
        public event Action Changed;

        public NameplateSource(NetworkServices services, int sceneHandle)
        {
            _services = services ?? throw new ArgumentNullException(nameof(services));
            _scene = sceneHandle;

            // 알림을 먼저 걸고 현재값을 읽어 등록 직후의 변화를 놓치지 않는다
            // (SpectatorHudSource 와 같은 순서).
            PlayerNameplates.Changed += Rebuild;
            _services.NetworkSceneLoaded += Rebuild;

            Rebuild();
        }

        private void Rebuild()
        {
            if (_disposed) { return; }

            PlayerNameplates.CopyForScene(_scene, _anchors);

            var roster = _services != null ? _services.MatchParticipants : null;
            var viewerRole = NameplateRosterRules.ViewerRole(roster);

            _entries.Clear();

            for (var i = 0; i < _anchors.Count; i++)
            {
                var anchor = _anchors[i];

                // 디스폰 도중 앵커 Transform 이 파괴됐을 수 있다. Unity 의 == 오버로드로 잡는다.
                if (anchor.Head == null) { continue; }

                if (NameplateRosterRules.TryResolve(
                        anchor.OwnerEncoded, anchor.IsLocal, viewerRole, roster,
                        out var name, out var relation) == false)
                {
                    continue;
                }

                _entries.Add(new NameplateEntry(anchor.Head, name, relation));
            }

            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (_disposed) { return; }
            _disposed = true;

            PlayerNameplates.Changed -= Rebuild;
            if (_services != null) { _services.NetworkSceneLoaded -= Rebuild; }

            _entries.Clear();
        }
    }

    /// <summary>
    /// 한 아바타의 이름표. <b>자리는 참조로 든다</b> — View 가 <see cref="Head"/> 의
    /// <c>position</c> 을 매 프레임 읽어 라벨을 따라 붙인다. 이름·색은 집합이 바뀔 때 정해진다.
    /// </summary>
    public readonly struct NameplateEntry
    {
        /// <summary>이름표가 붙을 머리 위 지점. 매 프레임 <c>position</c> 을 읽는다.</summary>
        public readonly Transform Head;

        /// <summary>표시 이름. 빈 값은 <see cref="NameplateSource"/> 가 이미 걸렀다.</summary>
        public readonly string Name;

        /// <summary>보는 사람 기준 아군(흰)·적(빨강). 색값은 View 가 로비 리소스에서 옮긴다.</summary>
        public readonly NameplateRelation Relation;

        public NameplateEntry(Transform head, string name, NameplateRelation relation)
        {
            Head = head;
            Name = name;
            Relation = relation;
        }
    }
}
