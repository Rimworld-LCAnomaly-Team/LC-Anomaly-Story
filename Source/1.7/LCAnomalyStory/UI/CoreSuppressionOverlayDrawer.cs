using System.Collections.Generic;
using LCAnomalyCore.GameComponent;
using LCAnomalyStory.Bosses;
using UnityEngine;
using Verse;

namespace LCAnomalyStory.UI
{
    /// <summary>
    /// 核心抑制屏幕边界滤镜、状态警示条与活跃 Boss（殷红迷雾 / 调律者）血条 HUD 绘制器。
    /// </summary>
    public static class CoreSuppressionOverlayDrawer
    {
        public static void DrawOnGUI()
        {
            if (Event.current == null
                || Event.current.type != EventType.Repaint
                || Current.ProgramState != ProgramState.Playing
                || Find.CurrentMap == null
                || Application.isBatchMode)
            {
                return;
            }

            GameComponent_LC lc = GameComponent_LC.Instance;
            if (lc == null)
            {
                return;
            }

            string overlayKind = lc.ActiveSuppressionOverlayKind;
            string bannerText = lc.ActiveSuppressionBannerText;
            if (!overlayKind.NullOrEmpty())
            {
                Color tint = ResolveOverlayColor(overlayKind);
                DrawScreenEdgeVignette(tint, overlayKind);
                if (!bannerText.NullOrEmpty())
                {
                    DrawTopBanner(bannerText, tint);
                }
            }

            Pawn activeBoss = FindActiveBossOnMap(Find.CurrentMap);
            if (activeBoss != null)
            {
                DrawBossHealthBar(activeBoss);
            }
        }

        private static Color ResolveOverlayColor(string kind)
        {
            switch (kind)
            {
                case "Malkuth": return new Color(0.95f, 0.56f, 0.16f);
                case "Yesod": return new Color(0.58f, 0.34f, 0.92f);
                case "Hod": return new Color(0.92f, 0.74f, 0.24f);
                case "Netzach": return new Color(0.22f, 0.80f, 0.42f);
                case "Tiphereth": return new Color(0.96f, 0.82f, 0.26f);
                case "Chesed": return new Color(0.28f, 0.68f, 0.96f);
                case "Gebura": return new Color(0.92f, 0.18f, 0.22f);
                case "Hokma": return new Color(0.68f, 0.72f, 0.80f);
                case "Binah": return new Color(0.86f, 0.68f, 0.22f);
                case "Architecture": return new Color(0.98f, 0.94f, 0.78f);
                default: return new Color(0.86f, 0.66f, 0.22f);
            }
        }

        private static void DrawScreenEdgeVignette(Color tint, string kind)
        {
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.realtimeSinceStartup * 3.2f);
            float w = Verse.UI.screenWidth;
            float h = Verse.UI.screenHeight;
            float border = 8f;

            GUI.color = new Color(tint.r, tint.g, tint.b, 0.28f * pulse);
            GUI.DrawTexture(new Rect(0f, 0f, w, border), BaseContent.WhiteTex);
            GUI.DrawTexture(new Rect(0f, h - border, w, border), BaseContent.WhiteTex);
            GUI.DrawTexture(new Rect(0f, 0f, border, h), BaseContent.WhiteTex);
            GUI.DrawTexture(new Rect(w - border, 0f, border, h), BaseContent.WhiteTex);

            if (kind == "Yesod")
            {
                GUI.color = new Color(tint.r * 0.4f, tint.g * 0.3f, tint.b * 0.6f, 0.05f * pulse);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), BaseContent.WhiteTex);
            }
            else if (kind == "Netzach")
            {
                GUI.color = new Color(0.12f, 0.45f, 0.22f, 0.06f * pulse);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), BaseContent.WhiteTex);
            }

            GUI.color = Color.white;
        }

        private static void DrawTopBanner(string text, Color accent)
        {
            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            Color oldColor = GUI.color;

            try
            {
                float boxW = Mathf.Min(560f, Verse.UI.screenWidth - 40f);
                Rect bannerRect = new Rect((Verse.UI.screenWidth - boxW) * 0.5f, 76f, boxW, 24f);
                Widgets.DrawBoxSolidWithOutline(bannerRect, new Color(0.06f, 0.07f, 0.09f, 0.88f), accent);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = Color.Lerp(Color.white, accent, 0.30f);
                Widgets.LabelFit(bannerRect.ContractedBy(8f, 0f), text);
            }
            finally
            {
                Text.Font = oldFont;
                Text.Anchor = oldAnchor;
                GUI.color = oldColor;
            }
        }

        private static Pawn FindActiveBossOnMap(Map map)
        {
            var pawns = map?.mapPawns?.AllPawnsSpawned;
            if (pawns == null)
            {
                return null;
            }

            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn p = pawns[i];
                if (p != null && !p.Dead && !p.Destroyed && p.TryGetComp<CompSuppressionBoss>() != null)
                {
                    return p;
                }
            }

            return null;
        }

        private static void DrawBossHealthBar(Pawn boss)
        {
            CompSuppressionBoss comp = boss.TryGetComp<CompSuppressionBoss>();
            if (comp == null)
            {
                return;
            }

            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            Color oldColor = GUI.color;

            try
            {
                float hpPct = Mathf.Clamp01(boss.health?.summaryHealth?.SummaryHealthPercent ?? 1f);
                Color accent = comp.BossStyle == "Arbiter"
                    ? new Color(0.92f, 0.74f, 0.24f)
                    : new Color(0.92f, 0.20f, 0.24f);

                float barW = Mathf.Min(480f, Verse.UI.screenWidth - 40f);
                Rect panelRect = new Rect((Verse.UI.screenWidth - barW) * 0.5f, 104f, barW, 38f);
                Widgets.DrawBoxSolidWithOutline(panelRect, new Color(0.06f, 0.05f, 0.07f, 0.92f), accent);

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                string title = $"{boss.LabelShortCap}  —  PHASE {comp.CurrentPhase}/3";
                Widgets.LabelFit(new Rect(panelRect.x + 10f, panelRect.y + 2f, panelRect.width - 72f, 18f), title);

                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = accent;
                Widgets.Label(new Rect(panelRect.xMax - 64f, panelRect.y + 2f, 54f, 18f), Mathf.RoundToInt(hpPct * 100f) + "%");

                Rect gaugeBg = new Rect(panelRect.x + 8f, panelRect.y + 22f, panelRect.width - 16f, 10f);
                Widgets.DrawBoxSolidWithOutline(gaugeBg, new Color(0.14f, 0.12f, 0.14f, 0.95f), new Color(0.35f, 0.30f, 0.32f));
                Rect inner = gaugeBg.ContractedBy(1f);
                if (hpPct > 0f)
                {
                    Widgets.DrawBoxSolid(new Rect(inner.x, inner.y, Mathf.Max(2f, inner.width * hpPct), inner.height), accent);
                }

                // Phase threshold notches at 30% & 65%
                GUI.color = new Color(0.08f, 0.08f, 0.10f, 0.95f);
                GUI.DrawTexture(new Rect(inner.x + inner.width * 0.30f, inner.y, 2f, inner.height), BaseContent.WhiteTex);
                GUI.DrawTexture(new Rect(inner.x + inner.width * 0.65f, inner.y, 2f, inner.height), BaseContent.WhiteTex);
            }
            finally
            {
                Text.Font = oldFont;
                Text.Anchor = oldAnchor;
                GUI.color = oldColor;
            }
        }
    }
}
