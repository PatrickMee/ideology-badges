using UnityEngine;

namespace IdeologyBadges
{
    internal static class BadgeLayout
    {
        internal const float SizeAtScaleOne = 14f;
        internal const float PaddingAtScaleOne = 2f;
        internal const float BackingInsetAtScaleOne = 1f;

        internal static bool TryCalculate(
            Rect entryRect,
            float scale,
            out Rect badgeRect,
            out Rect backingRect)
        {
            badgeRect = default(Rect);
            backingRect = default(Rect);

            if (!IsFinite(scale) || scale <= 0f ||
                !IsFinite(entryRect.x) || !IsFinite(entryRect.y) ||
                !IsFinite(entryRect.width) || !IsFinite(entryRect.height) ||
                entryRect.width <= 0f || entryRect.height <= 0f)
            {
                return false;
            }

            float badgeSize = SizeAtScaleOne * scale;
            float padding = PaddingAtScaleOne * scale;
            float requiredSize = badgeSize + padding * 2f;
            if (entryRect.width < requiredSize || entryRect.height < requiredSize)
            {
                return false;
            }

            badgeRect = new Rect(
                entryRect.xMax - badgeSize - padding,
                entryRect.y + padding,
                badgeSize,
                badgeSize);

            float backingInset = BackingInsetAtScaleOne * scale;
            backingRect = new Rect(
                badgeRect.x - backingInset,
                badgeRect.y - backingInset,
                badgeRect.width + backingInset * 2f,
                badgeRect.height + backingInset * 2f);

            return true;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
