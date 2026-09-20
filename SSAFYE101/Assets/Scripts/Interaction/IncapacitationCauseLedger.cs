using System.Collections.Generic;
using GetOut.Core;

namespace GetOut.Interaction
{
    // 누가 무엇에 당해 지금 못 움직이는가 — 원인의 장부(Host).
    //
    // 거는 쪽이 적고(Note) 표시하는 쪽이 읽는다(CauseOf). 상태 자체는 우리 것이 아니라 Player 의
    // 체력 상태라, 이 장부는 <b>사실을 만들지 않고 따라간다</b>: 답할 때 지금 걸린 종류를 같이 받아
    // 적어 둔 종류와 맞을 때만 원인을 돌려준다.
    //
    // <b>왜 종류를 맞춰 보나.</b> 원인만 들고 있으면 옛 원인이 새 상태에 붙는다 — 테이저(행동 불가)로
    // 적어 둔 값이 그대로 남아 있다가, 그 뒤 체력이 깎여 기절하면 "테이저에 기절했다"가 된다.
    // 상태가 풀리는 순간을 우리는 못 본다(Player 의 타이머가 끝낸다). 그래서 「같은 종류가 계속
    // 걸려 있는 동안만 유효」로 좁힌다. 종류가 바뀌거나 풀리면 원인은 Unknown 이다.
    //
    // 같은 종류가 연달아 걸리면(테이저 → 테이저) 마지막 기록이 이긴다 — 늦게 건 쪽이 지금의 원인이다.
    public sealed class IncapacitationCauseLedger
    {
        private readonly struct Note
        {
            public readonly IncapacitationKind Kind;
            public readonly IncapacitationCause Cause;

            public Note(IncapacitationKind kind, IncapacitationCause cause)
            {
                Kind = kind;
                Cause = cause;
            }
        }

        private readonly Dictionary<int, Note> _notes = new Dictionary<int, Note>();

        // 걸었다고 적는다. None 을 걸 수는 없으므로(그것은 해제다) 들어오면 지운다.
        public void NoteApplied(int actorId, IncapacitationKind kind, IncapacitationCause cause)
        {
            if (kind == IncapacitationKind.None)
            {
                _notes.Remove(actorId);
                return;
            }
            _notes[actorId] = new Note(kind, cause);
        }

        // 지금 걸린 종류에 대응하는 원인. 모르면 Unknown 이다 — 우리가 걸지 않은 전이
        // (체력 소진 기절)가 그렇다.
        public IncapacitationCause CauseOf(int actorId, IncapacitationKind currentKind)
        {
            if (currentKind == IncapacitationKind.None)
            {
                return IncapacitationCause.Unknown;
            }
            if (!_notes.TryGetValue(actorId, out Note note) || note.Kind != currentKind)
            {
                return IncapacitationCause.Unknown;
            }
            return note.Cause;
        }

        // 배우가 경기에서 빠질 때 — 기록을 남겨 둬도 CauseOf 가 종류로 거르지만, 재접속한 같은
        // 번호에 옛 원인이 붙을 수 있어 입구를 둔다.
        public void Forget(int actorId) => _notes.Remove(actorId);

        public void Clear() => _notes.Clear();
    }
}
