using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace IdeologyBadges
{
    [HarmonyPatch(
        typeof(ColonistBarColonistDrawer),
        nameof(ColonistBarColonistDrawer.DrawColonist),
        new[] { typeof(Rect), typeof(Pawn), typeof(Map), typeof(bool), typeof(bool) })]
    internal static class ColonistBarIdeologyBadgePatch
    {
        private const int BadgeDrawErrorKey = 18831709;

        private static readonly Color BackingColor = new Color(0f, 0f, 0f, 0.55f);

        [HarmonyPostfix]
        private static void DrawIdeologyBadge(Rect rect, Pawn colonist)
        {
            Color previousColor = GUI.color;

            try
            {
                if (!ModsConfig.IdeologyActive || colonist == null)
                {
                    return;
                }

                Ideo ideology = colonist.Ideo;
                if (ideology == null)
                {
                    return;
                }

                Texture2D icon = ideology.Icon;
                if (BaseContent.NullOrBad(icon))
                {
                    return;
                }

                float scale = Find.ColonistBar != null ? Find.ColonistBar.Scale : 1f;
                Rect badgeRect;
                Rect backingRect;
                if (!BadgeLayout.TryCalculate(rect, scale, out badgeRect, out backingRect))
                {
                    return;
                }

                if (!BaseContent.NullOrBad(BaseContent.WhiteTex))
                {
                    GUI.color = BackingColor;
                    GUI.DrawTexture(backingRect, BaseContent.WhiteTex);
                }

                GUI.color = previousColor;
                ideology.DrawIcon(badgeRect);
            }
            catch (Exception exception)
            {
                Log.ErrorOnce("[Ideology Badges] Failed to draw an ideology badge.\n" + exception, BadgeDrawErrorKey);
            }
            finally
            {
                GUI.color = previousColor;
            }
        }
    }
}
