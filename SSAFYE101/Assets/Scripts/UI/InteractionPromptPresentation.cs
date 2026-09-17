using UnityEngine;

namespace GetOut.UI
{
    /// <summary>표시 시간만 관리한다. 유지 시간·권한·진행률·성공 여부를 계산하지 않는다.</summary>
    public sealed class InteractionPromptPresentation
    {
        private InteractionPromptSnapshot _live;
        private InteractionPromptSnapshot _pending;
        private InteractionPromptSnapshot _feedback;
        private InteractionPromptSnapshot _beforeFeedback;
        private bool _hasPending;
        private bool _hasFeedback;
        private bool _suppressed;
        private float _stableFor;
        private float _swapTime = -1;
        private float _feedbackTime;
        private bool _reduceMotion;
        public InteractionPromptSnapshot Displayed { get; private set; }
        public float Alpha { get; private set; }
        public float ContentAlpha { get; private set; } = 1;
        public int Revision { get; private set; }

        public bool ReduceMotion
        {
            get => _reduceMotion;
            set
            {
                _reduceMotion = value;
                if (!value) return;
                if (_swapTime >= 0) CommitPending();
                ContentAlpha = 1;
                Alpha = Displayed.State == InteractionPromptState.Hidden ? 0 : 1;
            }
        }

        public void Reset()
        {
            _live = _pending = _feedback = _beforeFeedback = Displayed = default;
            _hasPending = _hasFeedback = _suppressed = false;
            _stableFor = _feedbackTime = Alpha = 0;
            _swapTime = -1;
            ContentAlpha = 1;
            Revision++;
        }

        public void SetCurrent(InteractionPromptSnapshot current)
        {
            // 늦은 구독의 결과 Snapshot도 받되, 반복 공급이 표시 시간을 연장하지 않는다.
            if (IsFeedback(current.State))
            {
                // 결과 Snapshot은 늦은 구독/한 틱 완료에서도 표시한다. 같은 사건의 반복 공급은 시간을 늘리지 않는다.
                if (_feedback.SameContent(current)) return;
                if (_hasFeedback && _feedback.TargetId == current.TargetId && _feedback.State == current.State)
                {
                    // 표시 중 언어만 바뀐 경우 남은 시간을 늘리지 않는다.
                    _feedback = current; SetDisplayed(current); return;
                }
                _live = new InteractionPromptSnapshot(current.TargetId, InteractionPromptState.Available,
                    string.Empty, current.Primary, current.Secondary);
                ShowFeedback(current);
                // 실제 현재 대상은 Source의 다음 Snapshot으로만 복귀한다. 결과 문구를 일반 안내로 재사용하지 않는다.
                _live = default;
                return;
            }
            _live = current;
            _suppressed = false;
            if (current.State == InteractionPromptState.Hidden)
            {
                _hasFeedback = _hasPending = false;
                _swapTime = -1;
                SetDisplayed(default);
                return;
            }
            if (_hasFeedback)
            {
                if (_feedback.TargetId == current.TargetId) return;
                _hasFeedback = false;
            }
            Queue(current);
        }

        public void ShowFeedback(InteractionPromptSnapshot feedback)
        {
            if (_hasFeedback && _feedback.SameContent(feedback)) return;
            if (!IsFeedback(feedback.State) || _live.State == InteractionPromptState.Hidden || feedback.TargetId != _live.TargetId) return;
            _beforeFeedback = Displayed;
            _feedback = feedback;
            _feedbackTime = 0;
            _hasFeedback = true;
            _hasPending = false;
            _swapTime = -1;
            ContentAlpha = 1;
            bool completionFill = !_reduceMotion && feedback.State == InteractionPromptState.Complete && _beforeFeedback.State == InteractionPromptState.Hold;
            SetDisplayed(completionFill ? _beforeFeedback.WithProgress(1) : feedback);
        }

        private static bool IsFeedback(InteractionPromptState state) => state == InteractionPromptState.Complete ||
            state == InteractionPromptState.Error || state == InteractionPromptState.Interrupted;

        private void Queue(InteractionPromptSnapshot snapshot)
        {
            if (Displayed.SameContent(snapshot) && !_hasPending)
            {
                if (Displayed.Progress01 != snapshot.Progress01) SetDisplayed(snapshot);
                return;
            }
            if (!_hasPending || !_pending.SameContent(snapshot))
            {
                _stableFor = 0;
                _swapTime = -1;
                ContentAlpha = 1;
            }
            _pending = snapshot;
            _hasPending = true;
        }

        public void Advance(float unscaledDeltaTime)
        {
            float dt = Mathf.Max(0, unscaledDeltaTime);
            if (_hasFeedback)
            {
                _feedbackTime += dt;
                float emphasis = !_reduceMotion && _feedback.State == InteractionPromptState.Complete && _beforeFeedback.State == InteractionPromptState.Hold ? .14f : 0;
                if (_feedbackTime >= emphasis && !Displayed.SameContent(_feedback)) SetDisplayed(_feedback);
                float duration = _feedback.State == InteractionPromptState.Error ? 1 : .4f;
                if (_feedbackTime >= emphasis + duration)
                {
                    _hasFeedback = false;
                    if (_feedback.State == InteractionPromptState.Complete)
                    {
                        _suppressed = true;
                        SetDisplayed(default);
                    }
                    else if (_live.State == InteractionPromptState.Hidden) SetDisplayed(default);
                    else Queue(_live);
                }
            }
            if (_hasPending && !_hasFeedback && !_suppressed)
            {
                _stableFor += dt;
                // 최초 대상은 즉시 표시하고 다른 유효 대상은 80ms 안정화한다.
                bool stable = Displayed.State == InteractionPromptState.Hidden || Displayed.TargetId == _pending.TargetId || _stableFor >= .08f;
                if (stable)
                {
                    if (_reduceMotion || Displayed.State == InteractionPromptState.Hidden) CommitPending();
                    else
                    {
                        if (_swapTime < 0) _swapTime = 0;
                        _swapTime += dt;
                        ContentAlpha = _swapTime < .04f ? 1 - _swapTime / .04f : Mathf.Clamp01((_swapTime - .04f) / .04f);
                        if (_swapTime >= .04f && !Displayed.SameContent(_pending)) SetDisplayed(_pending);
                        if (_swapTime >= .08f) CommitPending();
                    }
                }
            }
            float goal = Displayed.State == InteractionPromptState.Hidden ? 0 : 1;
            Alpha = _reduceMotion ? goal : Mathf.MoveTowards(Alpha, goal, dt / (goal == 1 ? .1f : .08f));
        }

        private void CommitPending()
        {
            if (_hasPending) SetDisplayed(_pending);
            _hasPending = false;
            _swapTime = -1;
            ContentAlpha = 1;
        }
        private void SetDisplayed(InteractionPromptSnapshot snapshot) { Displayed = snapshot; Revision++; }
    }
}
