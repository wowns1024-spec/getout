using System;
using System.Collections.Generic;
using UnityEngine;

namespace GetOut.UI
{
    /// <summary>로컬 집주인의 해석된 표시 상태. 진행률·완료·회수 가능 여부는 외부에서 확정한다.</summary>
    public sealed class HomeownerTrapHudSnapshot
    {
        public bool Visible { get; set; }
        public IReadOnlyList<HomeownerTrapHudItem> Items { get; set; } = Array.Empty<HomeownerTrapHudItem>();
        public int SelectedIndex { get; set; } = -1;
        public bool WheelOpen { get; set; }
        public int WheelAnchorIndex { get; set; }
        public int CandidateIndex { get; set; } = -1;
        public string SelectionBinding { get; set; } = string.Empty;
        public string SelectionHint { get; set; } = string.Empty;
        public string ReleaseHint { get; set; } = string.Empty;
        public string CancelHint { get; set; } = string.Empty;
        public string EmptyLabel { get; set; } = string.Empty;
        public string RoleLabel { get; set; } = string.Empty;
        public string CableTieQuantity { get; set; } = string.Empty;
        public string CableTieLabel { get; set; } = string.Empty;
        public HomeownerTrapHudState State { get; set; }
        public string ActionBinding { get; set; } = string.Empty;
        public string ActionLabel { get; set; } = string.Empty;
        public string DetailLabel { get; set; } = string.Empty;
        public string ShortDetailLabel { get; set; } = string.Empty;
        public float? Progress01 { get; set; }
        public string ProgressLabel { get; set; } = string.Empty;
        public string AccessibleText { get; set; } = string.Empty;
        public long FeedbackId { get; set; }
        public float FeedbackDurationSeconds { get; set; }
        // 모듈 어댑터가 실제 로컬 집주인인지 확인한 뒤 Visible을 공급해야 한다.
        public bool ShowWheel => Visible && WheelOpen && Items != null && Items.Count > 1;
        public float? DisplayProgress => Progress01.HasValue && !float.IsNaN(Progress01.Value) && !float.IsInfinity(Progress01.Value)
            ? Mathf.Clamp01(Progress01.Value) : null;
    }
}

