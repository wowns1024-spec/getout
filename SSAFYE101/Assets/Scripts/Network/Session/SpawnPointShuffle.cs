using System.Collections.Generic;

namespace GetOut.Network
{
    /// <summary>
    /// 같은 역할 칸끼리만 자리를 맞바꾼다. 씬도 Fusion 도 모르는 순수 함수다.
    ///
    /// <para>
    /// <b>왜 「고르는 순간」이 아니라 「순서를 섞을 때」인가.</b>
    /// <see cref="SpawnAssignment.Assign"/> 은 스폰마다 다시 계산된다 — 5명이면 5번이다.
    /// 무작위를 고르는 자리에 넣으면 계산마다 다른 답이 나오고, 뒤에 오는 사람이
    /// 앞사람의 배정과 어긋나 <b>두 사람이 같은 자리에 선다.</b>
    /// 그래서 무작위는 정렬 직후에 <b>한 번만</b> 넣고, 씨앗을 경기당 고정한다.
    /// 그러면 <c>Assign</c> 은 그대로 「첫 번째 빈 칸」을 집으면 되고 순수 함수로 남는다.
    /// </para>
    ///
    /// <para>
    /// <b>역할 배치는 보존된다.</b> 대상 역할이 아닌 칸은 제자리이고, 대상 칸들은
    /// 자기들 자리 안에서만 섞인다. 그래서 섞은 뒤에도 각 칸의 역할이 그대로다 —
    /// <c>Assign</c> 이 보는 역할 배열의 모양이 바뀌지 않는다.
    /// </para>
    ///
    /// <see cref="SpawnAssignment"/> 와 같은 이유로 뺐다 — 역할 목록만 받게 하면
    /// 손으로 그린 표가 그대로 테스트가 된다.
    /// </summary>
    public static class SpawnPointShuffle
    {
        /// <summary>
        /// 같은 역할 칸끼리만 자리를 맞바꾼 순서를 돌려준다.
        /// 돌려주는 값의 <c>i</c> 번째는 <b>새 <c>i</c> 번 자리에 놓일 원래 색인</b>이다.
        ///
        /// <para>
        /// <b>씨앗이 같으면 결과가 같다.</b> 같은 경기 안에서 몇 번을 불러도 같은 순서가
        /// 나와야 위 「두 사람이 같은 자리」가 막힌다. 그래서 난수를 여기서 직접 만든다 —
        /// <c>System.Random</c> 은 런타임 판에 따라 같은 씨앗에 다른 값을 낼 수 있다.
        /// </para>
        ///
        /// <para>
        /// <b>대상 칸이 0개나 1개면 항등이다.</b> 섞을 것이 없으면 지금 동작과 같다 —
        /// 씬에 집주인 지점이 하나뿐인 동안 이 변경은 아무것도 바꾸지 않는다.
        /// </para>
        /// </summary>
        /// <param name="pointRoles">
        /// 지점의 역할. <b>이미 정렬된 순서여야 한다</b>
        /// (<see cref="SpawnAssignment.ComparePoints"/> 로 정렬한 뒤에 부른다).
        /// </param>
        /// <param name="target">섞을 역할. 이 역할이 아닌 칸은 제자리다.</param>
        /// <param name="seed">경기당 고정된 값. 경기가 바뀌면 달라져야 한다.</param>
        /// <returns>
        /// 길이가 <paramref name="pointRoles"/> 와 같은 순서표.
        /// <c>null</c> 이거나 비어 있으면 빈 배열.
        /// </returns>
        public static int[] BuildOrder(IReadOnlyList<SpawnRole> pointRoles, SpawnRole target, int seed)
        {
            var count = pointRoles?.Count ?? 0;

            var order = new int[count];

            for (var i = 0; i < count; i++) { order[i] = i; }

            if (count == 0) { return order; }

            // 대상 칸의 자리만 모은다. 이 자리들 안에서만 값을 맞바꾼다.
            var slots = new List<int>();

            for (var i = 0; i < count; i++)
            {
                if (pointRoles[i] == target) { slots.Add(i); }
            }

            // 하나면 맞바꿀 상대가 없다. 0개도 같다.
            if (slots.Count < 2) { return order; }

            var state = ToState(seed);

            // Fisher-Yates — 뒤에서 앞으로. slots 가 가리키는 자리끼리만 바꾼다.
            for (var i = slots.Count - 1; i > 0; i--)
            {
                var j = (int)(NextRandom(ref state) % (uint)(i + 1));

                var here = slots[i];
                var there = slots[j];

                var kept = order[here];

                order[here] = order[there];
                order[there] = kept;
            }

            return order;
        }

        /// <summary>
        /// <see cref="BuildOrder"/> 가 준 순서표대로 배열을 다시 늘어놓는다.
        ///
        /// <para>
        /// <b>타입을 모른다.</b> 스포너는 <c>PlayerSpawnPoint</c> 배열을 넘기지만
        /// 이 함수는 그것을 알 필요가 없고, 그래서 테스트가 <c>int</c> 배열로 검증한다.
        /// </para>
        ///
        /// <para>
        /// <b>순열이 아니면 아무것도 하지 않는다.</b> 길이가 어긋나거나, 범위를 벗어난
        /// 색인이 있거나, 같은 색인이 두 번 나오면 손대지 않고 돌아간다.
        /// </para>
        ///
        /// <para>
        /// <b>왜 「그 자리만 건너뛰기」가 아니라 전부 포기인가.</b> 한 자리를 대체하면
        /// <b>같은 지점이 배열의 두 자리를 차지할 수 있다.</b> 그러면
        /// <see cref="SpawnAssignment.Assign"/> 이 서로 다른 두 슬롯에 같은 지점을 주고,
        /// 스폰 경로에는 겹침 검사가 없어 <b>두 사람이 겹쳐 서는데 경고도 나지 않는다</b> —
        /// 이 파일이 막으려는 바로 그 결함이다.
        /// 아무것도 하지 않으면 정렬된 순서가 그대로 쓰여 지금 동작과 같아진다.
        /// </para>
        /// </summary>
        public static void Apply<T>(T[] items, IReadOnlyList<int> order)
        {
            if (IsPermutation(items, order) == false) { return; }

            var source = new T[items.Length];

            for (var i = 0; i < items.Length; i++) { source[i] = items[i]; }

            for (var i = 0; i < items.Length; i++) { items[i] = source[order[i]]; }
        }

        /// <summary>
        /// 순서표가 <c>[0, items.Length)</c> 의 순열인가. 하나라도 어긋나면 거짓이다.
        /// </summary>
        private static bool IsPermutation<T>(T[] items, IReadOnlyList<int> order)
        {
            if (items == null || order == null) { return false; }
            if (items.Length != order.Count) { return false; }

            var seen = new bool[items.Length];

            for (var i = 0; i < order.Count; i++)
            {
                var from = order[i];

                if (from < 0 || from >= items.Length) { return false; }
                if (seen[from]) { return false; }

                seen[from] = true;
            }

            return true;
        }

        /// <summary>
        /// 씨앗을 난수 상태로 옮긴다. <b>0 이 되면 안 된다</b> —
        /// 아래 난수는 0에서 영원히 0을 낸다.
        /// </summary>
        private static uint ToState(int seed)
        {
            var state = (uint)seed;

            return state == 0u ? 0x9E3779B9u : state;
        }

        /// <summary>xorshift32. 같은 상태에서 같은 값이 나온다.</summary>
        private static uint NextRandom(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;

            return state;
        }
    }
}
