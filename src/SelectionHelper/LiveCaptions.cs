using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal static class NeonGlassPainter
{
    public static bool IsLightTheme { get { return AppConfig.ThemeId == "light"; } }

    public static Color BgTop
    {
        get
        {
            string t = AppConfig.ThemeId;
            if (t == "glacier") return Color.FromArgb(0x0A, 0x16, 0x28);
            if (t == "obsidian") return Color.FromArgb(0x13, 0x16, 0x1B);
            if (t == "light") return Color.FromArgb(0xF5, 0xF8, 0xFC);
            return Color.FromArgb(0x0E, 0x14, 0x22);
        }
    }

    public static Color BgMid
    {
        get
        {
            string t = AppConfig.ThemeId;
            if (t == "glacier") return Color.FromArgb(0x0F, 0x22, 0x3D);
            if (t == "obsidian") return Color.FromArgb(0x1A, 0x1E, 0x25);
            if (t == "light") return Color.FromArgb(0xEC, 0xF2, 0xF9);
            return Color.FromArgb(0x13, 0x1C, 0x2F);
        }
    }

    public static Color BgBot
    {
        get
        {
            string t = AppConfig.ThemeId;
            if (t == "glacier") return Color.FromArgb(0x0B, 0x19, 0x2E);
            if (t == "obsidian") return Color.FromArgb(0x15, 0x18, 0x1F);
            if (t == "light") return Color.FromArgb(0xF1, 0xF6, 0xFC);
            return Color.FromArgb(0x0F, 0x16, 0x25);
        }
    }

    public static Color CardBg
    {
        get
        {
            string t = AppConfig.ThemeId;
            if (t == "glacier") return Color.FromArgb(0x10, 0x21, 0x38);
            if (t == "obsidian") return Color.FromArgb(0x1C, 0x20, 0x28);
            if (t == "light") return Color.FromArgb(0xFF, 0xFF, 0xFF);
            return Color.FromArgb(0x13, 0x1B, 0x2C);
        }
    }

    public static Color CardBorder
    {
        get
        {
            string t = AppConfig.ThemeId;
            if (t == "glacier") return Color.FromArgb(0x21, 0x45, 0x6B);
            if (t == "obsidian") return Color.FromArgb(0x33, 0x39, 0x45);
            if (t == "light") return Color.FromArgb(0xCB, 0xD5, 0xE1);
            return Color.FromArgb(0x27, 0x36, 0x50);
        }
    }

    public static Color InputBg
    {
        get
        {
            if (IsLightTheme) return Color.FromArgb(0xFF, 0xFF, 0xFF);
            if (AppConfig.ThemeId == "obsidian") return Color.FromArgb(0x1E, 0x22, 0x2B);
            return Color.FromArgb(0x14, 0x1D, 0x2E);
        }
    }

    public static Color InputBorder
    {
        get
        {
            if (IsLightTheme) return Color.FromArgb(0xBF, 0xCB, 0xDB);
            if (AppConfig.ThemeId == "obsidian") return Color.FromArgb(0x47, 0x55, 0x69);
            return Color.FromArgb(0x38, 0x52, 0x7A);
        }
    }

    public static Color TextPrimary
    {
        get { return IsLightTheme ? Color.FromArgb(0x0F, 0x17, 0x2A) : Color.FromArgb(0xF1, 0xF5, 0xF9); }
    }

    public static Color TextSecondary
    {
        get { return IsLightTheme ? Color.FromArgb(0x47, 0x55, 0x69) : Color.FromArgb(0xB8, 0xC7, 0xDC); }
    }

    public static Color PillBg
    {
        get
        {
            if (IsLightTheme) return Color.FromArgb(235, 0xE2, 0xE8, 0xF0);
            if (AppConfig.ThemeId == "obsidian") return Color.FromArgb(145, 0x24, 0x29, 0x33);
            return Color.FromArgb(120, 0x1B, 0x25, 0x38);
        }
    }

    public static Color PillHover
    {
        get
        {
            if (IsLightTheme) return Color.FromArgb(245, 0xCB, 0xD5, 0xE1);
            if (AppConfig.ThemeId == "obsidian") return Color.FromArgb(190, 0x2F, 0x36, 0x44);
            return Color.FromArgb(168, 0x26, 0x35, 0x4E);
        }
    }

    public static Color PillBorder
    {
        get
        {
            if (IsLightTheme) return Color.FromArgb(210, 0xCB, 0xD5, 0xE1);
            if (AppConfig.ThemeId == "obsidian") return Color.FromArgb(140, 0x4B, 0x55, 0x63);
            return Color.FromArgb(115, 0x47, 0x55, 0x69);
        }
    }

    public static Color PillHoverBorder
    {
        get
        {
            if (IsLightTheme) return Color.FromArgb(235, 0x94, 0xA3, 0xB8);
            return Color.FromArgb(180, 0x64, 0x74, 0x8B);
        }
    }

    public static Color HighlightFill
    {
        get
        {
            if (IsLightTheme) return Color.FromArgb(240, 0x25, 0x63, 0xEB);
            if (AppConfig.ThemeId == "obsidian") return Color.FromArgb(175, 0x33, 0x41, 0x55);
            return Color.FromArgb(125, 0x1E, 0x3A, 0x5F);
        }
    }

    public static Color HighlightHover
    {
        get
        {
            if (IsLightTheme) return Color.FromArgb(255, 0x1D, 0x4E, 0xD8);
            if (AppConfig.ThemeId == "obsidian") return Color.FromArgb(215, 0x47, 0x55, 0x69);
            return Color.FromArgb(175, 0x1D, 0x4E, 0xD8);
        }
    }

    public static Color HighlightBorder
    {
        get
        {
            if (IsLightTheme) return Color.FromArgb(245, 0x1D, 0x4E, 0xD8);
            if (AppConfig.ThemeId == "obsidian") return Color.FromArgb(220, 0x94, 0xA3, 0xB8);
            return Color.FromArgb(220, 0x38, 0xBD, 0xF8);
        }
    }

    public static Color HighlightHoverBorder
    {
        get
        {
            if (IsLightTheme) return Color.FromArgb(255, 0x1E, 0x40, 0xAF);
            if (AppConfig.ThemeId == "obsidian") return Color.FromArgb(245, 0xCB, 0xD5, 0xE1);
            return Color.FromArgb(248, 0x7D, 0xD3, 0xFC);
        }
    }

    public static Color HighlightText { get { return Color.White; } }

    public static Color AccentBlue
    {
        get { return IsLightTheme ? Color.FromArgb(0x02, 0x84, 0xC7) : Color.FromArgb(0x38, 0xBD, 0xF8); }
    }

    public static Color AccentGreen
    {
        get { return IsLightTheme ? Color.FromArgb(0x16, 0xA3, 0x4A) : Color.FromArgb(0x22, 0xC5, 0x5E); }
    }

    public static Color DangerRed
    {
        get { return IsLightTheme ? Color.FromArgb(0xE1, 0x1D, 0x48) : Color.FromArgb(0xF4, 0x3F, 0x5E); }
    }

    public static Color DangerHoverBg
    {
        get { return IsLightTheme ? Color.FromArgb(235, 0xFE, 0xE2, 0xE2) : Color.FromArgb(150, 0x7F, 0x1D, 0x1D); }
    }

    public static Color DangerHoverBorder
    {
        get { return IsLightTheme ? Color.FromArgb(220, 0xF8, 0x71, 0x71) : Color.FromArgb(205, 0xF8, 0x71, 0x71); }
    }

    public static Color DangerHoverText
    {
        get { return IsLightTheme ? Color.FromArgb(0xB9, 0x1C, 0x1C) : Color.FromArgb(0xFC, 0xA5, 0xA5); }
    }

    public static GraphicsPath RoundRect(RectangleF r, float rad)
    {
        var p = new GraphicsPath();
        float d = Math.Min(rad * 2f, Math.Min(r.Width, r.Height));
        if (d <= 1f) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static LinearGradientBrush CreateRainbowBrush(RectangleF rect, int alpha)
    {
        string t = AppConfig.ThemeId;
        var br = new LinearGradientBrush(new PointF(rect.Left, rect.Top), new PointF(rect.Right, rect.Bottom),
            Color.FromArgb(alpha, 0xFF, 0x4D, 0x6D), Color.FromArgb(alpha, 0xEC, 0x48, 0x99));
        var cb = new ColorBlend(6);
        if (t == "glacier")
        {
            cb.Colors = new[]
            {
                Color.FromArgb(alpha, 0x22, 0xD3, 0xEE),
                Color.FromArgb(alpha, 0x38, 0xBD, 0xF8),
                Color.FromArgb(alpha, 0x60, 0xA5, 0xFA),
                Color.FromArgb(alpha, 0x81, 0x8C, 0xF8),
                Color.FromArgb(alpha, 0x38, 0xBD, 0xF8),
                Color.FromArgb(alpha, 0x22, 0xD3, 0xEE)
            };
        }
        else if (t == "obsidian")
        {
            cb.Colors = new[]
            {
                Color.FromArgb(alpha, 0x64, 0x74, 0x8B),
                Color.FromArgb(alpha, 0x94, 0xA3, 0xB8),
                Color.FromArgb(alpha, 0x47, 0x55, 0x69),
                Color.FromArgb(alpha, 0x94, 0xA3, 0xB8),
                Color.FromArgb(alpha, 0x64, 0x74, 0x8B),
                Color.FromArgb(alpha, 0x47, 0x55, 0x69)
            };
        }
        else if (t == "light")
        {
            cb.Colors = new[]
            {
                Color.FromArgb(alpha, 0x38, 0xBD, 0xF8),
                Color.FromArgb(alpha, 0x60, 0xA5, 0xFA),
                Color.FromArgb(alpha, 0xA7, 0x8B, 0xFA),
                Color.FromArgb(alpha, 0xF4, 0x72, 0xB6),
                Color.FromArgb(alpha, 0x34, 0xD3, 0x99),
                Color.FromArgb(alpha, 0x38, 0xBD, 0xF8)
            };
        }
        else
        {
            cb.Colors = new[]
            {
                Color.FromArgb(alpha, 0xFF, 0x4D, 0x6D),
                Color.FromArgb(alpha, 0xFF, 0xB8, 0x30),
                Color.FromArgb(alpha, 0x34, 0xD3, 0x99),
                Color.FromArgb(alpha, 0x38, 0xBD, 0xF8),
                Color.FromArgb(alpha, 0xA8, 0x55, 0xF7),
                Color.FromArgb(alpha, 0xEC, 0x48, 0x99)
            };
        }
        cb.Positions = new[] { 0f, 0.22f, 0.44f, 0.68f, 0.86f, 1f };
        br.InterpolationColors = cb;
        return br;
    }

    public static void PaintGlassSurface(Graphics g, int w, int h, float rad)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var full = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);
        using (var path = RoundRect(full, rad))
        {
            using (var bg = new LinearGradientBrush(new PointF(0, 0), new PointF(w, h), BgTop, BgBot))
            {
                var cb = new ColorBlend(3);
                cb.Colors = new[] { BgTop, BgMid, BgBot };
                cb.Positions = new[] { 0f, 0.52f, 1f };
                bg.InterpolationColors = cb;
                g.FillPath(bg, path);
            }

            if (AppConfig.ThemeId != "obsidian")
            {
                var oldClip = g.Clip;
                g.SetClip(path, CombineMode.Intersect);
                int auraA1 = IsLightTheme ? 24 : 42;
                int auraA2 = IsLightTheme ? 18 : 26;
                Color c1 = AppConfig.ThemeId == "glacier" ? Color.FromArgb(auraA1, 0x22, 0xD3, 0xEE) : Color.FromArgb(auraA1, 0x38, 0xBD, 0xF8);
                Color c2 = AppConfig.ThemeId == "glacier" ? Color.FromArgb(auraA2, 0x63, 0x66, 0xF1) : Color.FromArgb(auraA2, 0xFF, 0x5B, 0x79);
                using (var auraPath = new GraphicsPath())
                {
                    auraPath.AddEllipse(w * 0.48f, h * 0.30f, w * 0.65f, h * 1.15f);
                    using (var pgb = new PathGradientBrush(auraPath))
                    {
                        pgb.CenterColor = c1;
                        pgb.SurroundColors = new[] { Color.FromArgb(0, BgMid.R, BgMid.G, BgMid.B) };
                        g.FillPath(pgb, auraPath);
                    }
                }
                using (var auraPath2 = new GraphicsPath())
                {
                    auraPath2.AddEllipse(-w * 0.12f, -h * 0.28f, w * 0.55f, h * 0.72f);
                    using (var pgb = new PathGradientBrush(auraPath2))
                    {
                        pgb.CenterColor = c2;
                        pgb.SurroundColors = new[] { Color.FromArgb(0, BgTop.R, BgTop.G, BgTop.B) };
                        g.FillPath(pgb, auraPath2);
                    }
                }
                g.Clip = oldClip;
            }

            int glowA = AppConfig.ThemeId == "obsidian" ? 40 : (IsLightTheme ? 55 : 85);
            int borderA = AppConfig.ThemeId == "obsidian" ? 190 : 240;
            using (var outerBr = CreateRainbowBrush(full, glowA))
            using (var outerPen = new Pen(outerBr, 3.6f))
            {
                g.DrawPath(outerPen, path);
            }
            using (var mainBr = CreateRainbowBrush(full, borderA))
            using (var mainPen = new Pen(mainBr, 1.55f))
            {
                g.DrawPath(mainPen, path);
            }
            var innerRect = new RectangleF(2.0f, 2.0f, w - 4f, h - 4f);
            using (var innerPath = RoundRect(innerRect, Math.Max(2f, rad - 1.5f)))
            using (var hiPen = new Pen(IsLightTheme ? Color.FromArgb(140, 255, 255, 255) : Color.FromArgb(26, 255, 255, 255), 1f))
            {
                g.DrawPath(hiPen, innerPath);
            }
        }
    }

    public static void DrawMiniStar(Graphics g, RectangleF r)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
        float k = 0.22f;
        using (var path = new GraphicsPath())
        {
            path.AddBezier(cx, r.Top, cx, cy - r.Height * k, cx + r.Width * k, cy, r.Right, cy);
            path.AddBezier(r.Right, cy, cx + r.Width * k, cy, cx, cy + r.Height * k, cx, r.Bottom);
            path.AddBezier(cx, r.Bottom, cx, cy + r.Height * k, cx - r.Width * k, cy, r.Left, cy);
            path.AddBezier(r.Left, cy, cx - r.Width * k, cy, cx, cy - r.Height * k, cx, r.Top);
            path.CloseFigure();
            using (var br = new LinearGradientBrush(new PointF(r.Left, r.Top), new PointF(r.Right, r.Bottom),
                Color.FromArgb(0xFF, 0x4B, 0x6E), Color.FromArgb(0x38, 0xBD, 0xF8)))
            {
                var cb = new ColorBlend(4);
                cb.Colors = new[]
                {
                    Color.FromArgb(0xFF, 0x4B, 0x6E),
                    Color.FromArgb(0xFF, 0xD4, 0x26),
                    Color.FromArgb(0x22, 0xE5, 0x6B),
                    Color.FromArgb(0x38, 0xBD, 0xF8)
                };
                cb.Positions = new[] { 0f, 0.34f, 0.67f, 1f };
                br.InterpolationColors = cb;
                g.FillPath(br, path);
            }
        }
    }

    public static void DrawRowCard(Graphics g, RectangleF rect, Color barColor)
    {
        if (rect.Width <= 4 || rect.Height <= 4) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = RoundRect(rect, 9f))
        {
            int fillA = IsLightTheme ? 235 : 195;
            int borderA = IsLightTheme ? 200 : 150;
            using (var br = new SolidBrush(Color.FromArgb(fillA, CardBg.R, CardBg.G, CardBg.B))) g.FillPath(br, path);
            using (var pen = new Pen(Color.FromArgb(borderA, CardBorder.R, CardBorder.G, CardBorder.B), 1f)) g.DrawPath(pen, path);
        }
        var bar = new RectangleF(rect.X + 10f, rect.Y + 8f, 3.2f, Math.Max(14f, rect.Height - 16f));
        using (var barPath = RoundRect(bar, 1.6f))
        using (var barBr = new SolidBrush(barColor))
        {
            g.FillPath(barBr, barPath);
        }
    }

    public static void DrawDivider(Graphics g, float x1, float y, float x2)
    {
        Color c = IsLightTheme ? Color.FromArgb(95, 0x94, 0xA3, 0xB8) : Color.FromArgb(65, 0x94, 0xA3, 0xB8);
        using (var sepBr = new LinearGradientBrush(new PointF(x1, y), new PointF(x2, y), Color.Transparent, Color.Transparent))
        {
            var cb = new ColorBlend(4);
            cb.Colors = new[] { Color.FromArgb(0, c.R, c.G, c.B), c, c, Color.FromArgb(0, c.R, c.G, c.B) };
            cb.Positions = new[] { 0f, 0.18f, 0.82f, 1f };
            sepBr.InterpolationColors = cb;
            using (var pen = new Pen(sepBr, 1f)) g.DrawLine(pen, x1, y, x2, y);
        }
    }

    public static Bitmap CaptureFormOffscreen(Form form)
    {
        var prevStart = form.StartPosition;
        var prevOpacity = form.Opacity;
        var prevTaskbar = form.ShowInTaskbar;
        var prevTop = form.TopMost;
        form.StartPosition = FormStartPosition.Manual;
        form.ShowInTaskbar = false;
        form.TopMost = false;
        form.Opacity = 1.0;
        form.Location = new Point(-20000, -20000);
        form.Show();
        form.PerformLayout();
        form.Refresh();
        Application.DoEvents();
        var bmp = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
        form.Hide();
        form.StartPosition = prevStart;
        form.Opacity = prevOpacity;
        form.ShowInTaskbar = prevTaskbar;
        form.TopMost = prevTop;
        return bmp;
    }
}

sealed class NeonCapsuleButton : Control
{
    public string IconKind { get; set; }
    public bool Highlighted { get; set; }
    public bool DangerHover { get; set; }
    bool _hover;

    public NeonCapsuleButton(string text, string iconKind, bool highlighted, bool dangerHover)
    {
        Text = text;
        IconKind = iconKind ?? "";
        Highlighted = highlighted;
        DangerHover = dangerHover;
        Font = new Font("Segoe UI", 9f);
        ForeColor = NeonGlassPainter.TextPrimary;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        BackColor = Color.Transparent;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
        float rad = r.Height / 2f;

        Color fill;
        Color stroke;
        Color fg;
        if (!Enabled)
        {
            fill = NeonGlassPainter.IsLightTheme ? Color.FromArgb(140, 0xE2, 0xE8, 0xF0) : Color.FromArgb(70, 0x1E, 0x29, 0x3B);
            stroke = NeonGlassPainter.IsLightTheme ? Color.FromArgb(140, 0xCB, 0xD5, 0xE1) : Color.FromArgb(60, 0x47, 0x55, 0x69);
            fg = Color.FromArgb(130, 0x94, 0xA3, 0xB8);
        }
        else if (Highlighted)
        {
            fill = _hover ? NeonGlassPainter.HighlightHover : NeonGlassPainter.HighlightFill;
            stroke = _hover ? NeonGlassPainter.HighlightHoverBorder : NeonGlassPainter.HighlightBorder;
            fg = NeonGlassPainter.HighlightText;
        }
        else if (DangerHover && _hover)
        {
            fill = NeonGlassPainter.DangerHoverBg;
            stroke = NeonGlassPainter.DangerHoverBorder;
            fg = NeonGlassPainter.DangerHoverText;
        }
        else
        {
            fill = _hover ? NeonGlassPainter.PillHover : NeonGlassPainter.PillBg;
            stroke = _hover ? NeonGlassPainter.PillHoverBorder : NeonGlassPainter.PillBorder;
            fg = NeonGlassPainter.TextPrimary;
        }

        using (var path = NeonGlassPainter.RoundRect(r, rad))
        {
            if (Highlighted && Enabled)
            {
                Color gc = AppConfig.ThemeId == "obsidian" ? Color.FromArgb(50, 0x94, 0xA3, 0xB8) : Color.FromArgb(60, 0x38, 0xBD, 0xF8);
                using (var glowPen = new Pen(gc, 3f)) g.DrawPath(glowPen, path);
            }
            using (var br = new SolidBrush(fill)) g.FillPath(br, path);
            using (var pen = new Pen(stroke, 1.2f)) g.DrawPath(pen, path);
        }

        int textLeft = 0;
        int textRight = Width;
        float midY = Height / 2f;
        Color iconColor = Highlighted && Enabled ? Color.White : NeonGlassPainter.TextSecondary;

        if (IconKind == "expand")
        {
            float ix = 12f, iy = midY - 5.5f;
            using (var pen = new Pen(Highlighted ? Color.FromArgb(0xE0, 0xF2, 0xFE) : NeonGlassPainter.AccentBlue, 1.4f))
            using (var ip = NeonGlassPainter.RoundRect(new RectangleF(ix, iy, 12f, 11f), 2.5f))
            {
                g.DrawPath(pen, ip);
                g.DrawLine(pen, ix + 3f, iy + 5.5f, ix + 9f, iy + 5.5f);
                g.DrawLine(pen, ix + 3f, iy + 8f, ix + 7f, iy + 8f);
            }
            textLeft = 20;
        }
        else if (IconKind == "eye")
        {
            float ix = 12f, iy = midY - 4.5f;
            using (var pen = new Pen(iconColor, 1.35f))
            {
                g.DrawArc(pen, ix, iy, 12f, 9f, 0, 360);
                g.DrawEllipse(pen, ix + 4.3f, iy + 2.8f, 3.4f, 3.4f);
                g.DrawLine(pen, ix + 1f, iy + 8.5f, ix + 11f, iy + 0.5f);
            }
            textLeft = 22;
        }
        else if (IconKind == "stop")
        {
            float ix = 13f, iy = midY - 4.8f;
            using (var p = NeonGlassPainter.RoundRect(new RectangleF(ix, iy, 9.5f, 9.5f), 2.2f))
            using (var br = new SolidBrush(NeonGlassPainter.DangerRed))
            {
                g.FillPath(br, p);
            }
            textLeft = 18;
        }
        else if (IconKind == "font")
        {
            float ax = Width - 16f, ay = midY - 1.5f;
            using (var pen = new Pen(iconColor, 1.4f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                g.DrawLine(pen, ax, ay, ax + 3.5f, ay + 3.5f);
                g.DrawLine(pen, ax + 3.5f, ay + 3.5f, ax + 7f, ay);
            }
            textRight = Width - 14;
        }

        var textRect = new Rectangle(textLeft, 0, Math.Max(10, textRight - textLeft), Height);
        TextRenderer.DrawText(g, Text, Font, textRect, fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
    }
}

sealed class NeonSettingsDialog : Form
{
    Point _drag;
    public Action<Graphics> ExtraPaint { get; set; }

    public NeonSettingsDialog(int width, int height)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = NeonGlassPainter.BgTop;
        ForeColor = NeonGlassPainter.TextPrimary;
        Opacity = 0.97;
        ClientSize = new Size(width, height);
        UpdateRoundRegion();
        MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) _drag = Point.Subtract(Cursor.Position, new Size(Location)); };
        MouseMove += (s, e) => { if (e.Button == MouseButtons.Left) Location = Point.Subtract(Cursor.Position, new Size(_drag)); };
    }

    void UpdateRoundRegion()
    {
        using (var path = NeonGlassPainter.RoundRect(new RectangleF(0, 0, Width, Height), 16f))
        {
            var old = Region;
            Region = new Region(path);
            if (old != null) old.Dispose();
        }
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); UpdateRoundRegion(); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        NeonGlassPainter.PaintGlassSurface(e.Graphics, Width, Height, 16f);
        NeonGlassPainter.DrawMiniStar(e.Graphics, new RectangleF(18f, 15f, 18f, 18f));
        NeonGlassPainter.DrawDivider(e.Graphics, 16f, 46f, Width - 16f);
        if (ExtraPaint != null) ExtraPaint(e.Graphics);
    }
}

sealed class LiveCaptions : Form
{
    readonly Label original = new Label(), translation = new Label(), status = new Label();
    readonly Label sourceName = new Label(), targetName = new Label();
    readonly Queue<string> sourceLines = new Queue<string>(), targetLines = new Queue<string>();
    string sourcePending = "", targetPending = "", pairedSource = "", pairedTarget = "";
    readonly StringBuilder transcript = new StringBuilder();
    Form history;
    RichTextBox historyText;
    RectangleF sourceCardRect, targetCardRect;
    static readonly Regex sentenceEnd = new Regex(@"[.!?\u2026]+[""')]*|(?<!\d)\.(?=\s|$)[""')]*");
    int fontSize = 14;
    bool showSource = true;
    Process worker;
    volatile bool stopped;
    Point drag;
    static LiveCaptions current;

    static readonly string settingsFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GeminiFloatingBallEn", "captions-key.dat");

    public static void RunStandalone(bool configure)
    {
        bool first;
        using (var instance = new Mutex(true, "Local\\GeminiBallEnLiveCaptions", out first))
        {
            if (!first)
            {
                MessageBox.Show("Live Bilingual Captions are already open.", "Gemini Floating Ball");
                return;
            }
            Application.EnableVisualStyles();
            Open(configure);
            if (current != null && !current.IsDisposed) Application.Run(current);
        }
    }

    public static void CloseCurrent() { if (current != null && !current.IsDisposed) current.Close(); }
    public static void Open() { Open(false); }

    static bool IsLocalEndpoint(string url)
    {
        string u = (url ?? "").ToLowerInvariant();
        return u.Contains("localhost") || u.Contains("127.0.0.1");
    }

    static NeonSettingsDialog CreateSettingsDialog(
        bool configure,
        string savedKey,
        string savedTarget,
        Action<string, string, bool, string, string, string> onConfirm,
        Action onClear)
    {
        var prompt = new NeonSettingsDialog(524, 424) { Text = "Gemini API, Model & Language" };
        prompt.ExtraPaint = g =>
        {
            // Base URL input frame
            using (var p1 = NeonGlassPainter.RoundRect(new RectangleF(20f, 122f, 278f, 32f), 8f))
            using (var br = new SolidBrush(NeonGlassPainter.InputBg))
            using (var pen = new Pen(NeonGlassPainter.InputBorder, 1.1f))
            {
                g.FillPath(br, p1);
                g.DrawPath(pen, p1);
            }
            // Model input frame
            using (var p2 = NeonGlassPainter.RoundRect(new RectangleF(312f, 122f, 192f, 32f), 8f))
            using (var br = new SolidBrush(NeonGlassPainter.InputBg))
            using (var pen = new Pen(NeonGlassPainter.InputBorder, 1.1f))
            {
                g.FillPath(br, p2);
                g.DrawPath(pen, p2);
            }
            // API Key input frame
            using (var p3 = NeonGlassPainter.RoundRect(new RectangleF(20f, 206f, 484f, 34f), 8f))
            using (var br = new SolidBrush(NeonGlassPainter.InputBg))
            using (var pen = new Pen(NeonGlassPainter.InputBorder, 1.1f))
            {
                g.FillPath(br, p3);
                g.DrawPath(pen, p3);
            }
        };

        var titleLbl = new Label
        {
            Text = "API Provider, Model & Translation Language",
            UseMnemonic = false,
            Left = 44, Top = 14, Width = prompt.Width - 96, Height = 22,
            BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextPrimary,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold)
        };
        var closeBtn = new NeonCapsuleButton("x", "", false, true)
        {
            Left = prompt.Width - 44, Top = 11, Width = 28, Height = 26,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold)
        };
        closeBtn.Click += (s, e) => prompt.Close();

        string selectedProvider = AppConfig.ApiProvider;
        string initialUrl = string.IsNullOrEmpty(AppConfig.ApiBaseUrl)
            ? (selectedProvider == "openai" ? "https://api.openai.com/v1" : "https://generativelanguage.googleapis.com/v1beta")
            : AppConfig.ApiBaseUrl;
        string initialModel = AppConfig.ApiModel;

        var providerLbl = new Label
        {
            Text = "Selection API Provider",
            UseMnemonic = false,
            Left = 20, Top = 54, Width = 220, Height = 18,
            BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextSecondary,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
        };

        var baseUrlBox = new TextBox
        {
            Left = 28, Top = 129, Width = 262, Height = 20,
            BorderStyle = BorderStyle.None,
            BackColor = NeonGlassPainter.InputBg,
            ForeColor = NeonGlassPainter.TextPrimary,
            Font = new Font("Segoe UI", 9.2f),
            Text = initialUrl
        };
        var modelBox = new TextBox
        {
            Left = 320, Top = 129, Width = 176, Height = 20,
            BorderStyle = BorderStyle.None,
            BackColor = NeonGlassPainter.InputBg,
            ForeColor = NeonGlassPainter.TextPrimary,
            Font = new Font("Segoe UI", 9.2f),
            Text = initialModel
        };

        string[] presetNames = new[] { "Gemini", "OpenAI", "OpenRouter", "DeepSeek", "Ollama" };
        string[] presetProviders = new[] { "gemini", "openai", "openai", "openai", "openai" };
        string[] presetUrls = new[]
        {
            "https://generativelanguage.googleapis.com/v1beta",
            "https://api.openai.com/v1",
            "https://openrouter.ai/api/v1",
            "https://api.deepseek.com/v1",
            "http://localhost:11434/v1"
        };
        string[] presetModels = new[]
        {
            "gemini-3.5-flash-lite",
            "gpt-4o-mini",
            "google/gemini-2.5-flash",
            "deepseek-chat",
            "qwen2.5:7b"
        };

        int activePreset = 0;
        if (selectedProvider == "openai")
        {
            string uLow = initialUrl.ToLowerInvariant();
            if (uLow.Contains("openrouter")) activePreset = 2;
            else if (uLow.Contains("deepseek")) activePreset = 3;
            else if (IsLocalEndpoint(uLow)) activePreset = 4;
            else activePreset = 1;
        }

        var presetBtns = new NeonCapsuleButton[presetNames.Length];
        int px = 20;
        for (int i = 0; i < presetNames.Length; i++)
        {
            int idx = i;
            int w = (i == 2) ? 104 : (i == 3 ? 92 : 86);
            var btn = new NeonCapsuleButton(presetNames[i], "", i == activePreset, false)
            {
                Left = px, Top = 74, Width = w, Height = 28,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold)
            };
            btn.Click += (s, e) =>
            {
                selectedProvider = presetProviders[idx];
                baseUrlBox.Text = presetUrls[idx];
                modelBox.Text = presetModels[idx];
                for (int j = 0; j < presetBtns.Length; j++)
                {
                    presetBtns[j].Highlighted = (j == idx);
                    presetBtns[j].Invalidate();
                }
            };
            presetBtns[i] = btn;
            px += w + 8;
        }

        var urlLbl = new Label
        {
            Text = "API Base URL",
            UseMnemonic = false,
            Left = 20, Top = 105, Width = 200, Height = 16,
            BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextSecondary,
            Font = new Font("Segoe UI", 8.2f)
        };
        var modelLbl = new Label
        {
            Text = "Model Name",
            UseMnemonic = false,
            Left = 312, Top = 105, Width = 180, Height = 16,
            BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextSecondary,
            Font = new Font("Segoe UI", 8.2f)
        };

        var keyLabel = new Label
        {
            Text = savedKey == null
                ? "API Key (encrypted locally via DPAPI; optional for local Ollama; Gemini key needed for Captions)"
                : "Saved API key found. Leave blank to keep existing key, or enter a new key to replace it.",
            UseMnemonic = false,
            Left = 20, Top = 168, Width = prompt.Width - 40, Height = 34,
            BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextSecondary,
            Font = new Font("Segoe UI", 8.5f)
        };
        var key = new TextBox
        {
            Left = 28, Top = 214, Width = 468, Height = 22,
            BorderStyle = BorderStyle.None,
            BackColor = NeonGlassPainter.InputBg,
            ForeColor = NeonGlassPainter.TextPrimary,
            Font = new Font("Segoe UI", 10f),
            UseSystemPasswordChar = true
        };
        var remember = new CheckBox
        {
            Left = 20, Top = 248, Width = prompt.Width - 40, Height = 22,
            Text = "Remember key (encrypted for current Windows user)",
            UseMnemonic = false,
            Checked = savedKey != null,
            BackColor = Color.Transparent,
            ForeColor = NeonGlassPainter.TextSecondary,
            Font = new Font("Segoe UI", 8.8f)
        };
        if (configure) { remember.Checked = true; remember.Enabled = false; }

        var langLbl = new Label
        {
            Text = "Default Translation & Captions Target Language",
            UseMnemonic = false,
            Left = 20, Top = 284, Width = 400, Height = 18,
            BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextSecondary,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
        };

        string selectedLang = string.IsNullOrEmpty(savedTarget) ? AppConfig.TargetLang : savedTarget;
        var targetBtns = new NeonCapsuleButton[AppConfig.SupportedTargets.Length];
        int tx = 20;
        for (int i = 0; i < AppConfig.SupportedTargets.Length; i++)
        {
            string code = AppConfig.SupportedTargets[i];
            int idx = i;
            var tb = new NeonCapsuleButton(code.ToUpperInvariant(), "", string.Equals(selectedLang, code, StringComparison.OrdinalIgnoreCase), false)
            {
                Left = tx, Top = 308, Width = 54, Height = 30,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold)
            };
            tb.Click += (s, e) =>
            {
                selectedLang = code;
                for (int j = 0; j < targetBtns.Length; j++)
                {
                    targetBtns[j].Highlighted = (j == idx);
                    targetBtns[j].Invalidate();
                }
            };
            targetBtns[i] = tb;
            tx += 61;
        }

        var clear = new NeonCapsuleButton("Clear Key", "", false, true)
        {
            Left = 20, Top = 368, Width = 104, Height = 34,
            Enabled = savedKey != null || File.Exists(settingsFile)
        };
        var go = new NeonCapsuleButton(configure ? "Save Settings" : "Start Captions", "", true, false)
        {
            Left = prompt.Width - 150, Top = 368, Width = 130, Height = 34
        };

        Action submit = () =>
        {
            string value = string.IsNullOrWhiteSpace(key.Text) ? savedKey : key.Text.Trim();
            string urlVal = baseUrlBox.Text.Trim();
            string modelVal = modelBox.Text.Trim();
            bool allowEmptyKey = (selectedProvider == "openai") && IsLocalEndpoint(urlVal);
            if (string.IsNullOrWhiteSpace(value) && !allowEmptyKey)
            {
                MessageBox.Show(prompt, "Please enter an API Key.", "Gemini Floating Ball");
                return;
            }
            if (onConfirm != null) onConfirm(value ?? "", selectedLang, remember.Checked, selectedProvider, urlVal, modelVal);
            key.Clear();
        };

        clear.Click += (s, e) => { if (onClear != null) onClear(); };
        go.Click += (s, e) => submit();
        key.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; go.Focus(); submit(); }
            else if (e.KeyCode == Keys.Escape) { prompt.Close(); }
        };

        prompt.Controls.AddRange(new Control[]
        {
            titleLbl, closeBtn, providerLbl, urlLbl, modelLbl, baseUrlBox, modelBox,
            keyLabel, key, remember, langLbl, clear, go
        });
        prompt.Controls.AddRange(presetBtns);
        prompt.Controls.AddRange(targetBtns);
        return prompt;
    }

    public static void Open(bool configure)
    {
        if (current != null && !current.IsDisposed) { current.Activate(); return; }
        AppConfig.Reload();
        string savedKey = null, savedTarget = AppConfig.TargetLang;
        try
        {
            if (File.Exists(settingsFile))
            {
                var raw = ProtectedData.Unprotect(File.ReadAllBytes(settingsFile), null, DataProtectionScope.CurrentUser);
                try
                {
                    var fields = Encoding.UTF8.GetString(raw).Split(new[] { '\n' }, 2);
                    if (fields.Length == 2)
                    {
                        if (!string.IsNullOrWhiteSpace(fields[0])) savedTarget = fields[0].Trim();
                        savedKey = fields[1];
                    }
                }
                finally { Array.Clear(raw, 0, raw.Length); }
            }
        }
        catch
        {
            MessageBox.Show("Failed to read the saved API key. Please re-enter it.", "Gemini Floating Ball");
        }

        if (!configure && AppConfig.ApiProvider == "gemini" && !string.IsNullOrWhiteSpace(savedKey))
        {
            Start(savedKey, AppConfig.TargetLang);
            return;
        }

        NeonSettingsDialog prompt = null;
        prompt = CreateSettingsDialog(configure, savedKey, savedTarget,
            (value, language, shouldRemember, provider, baseUrl, model) =>
            {
                try
                {
                    AppConfig.SetApiProvider(provider);
                    AppConfig.SetApiBaseUrl(baseUrl);
                    AppConfig.SetApiModel(model);
                    AppConfig.SetTargetLang(language);
                    AppConfig.SaveSettings(null, null, null);

                    if (shouldRemember && !string.IsNullOrWhiteSpace(value))
                    {
                        SaveSettings(value, language);
                    }
                    else if (!shouldRemember && savedKey != null && File.Exists(settingsFile))
                    {
                        File.Delete(settingsFile);
                    }
                }
                catch
                {
                    MessageBox.Show(prompt, "Failed to update local settings. Check storage permissions.", "Gemini Floating Ball");
                    return;
                }

                if (!configure && provider != "gemini")
                {
                    MessageBox.Show(prompt, "Live Audio Captions requires the Gemini provider and a Gemini API key. Selection settings were saved.", "Gemini Floating Ball");
                    prompt.DialogResult = DialogResult.OK;
                    prompt.Close();
                    return;
                }

                prompt.DialogResult = DialogResult.OK;
                prompt.Close();
                if (!configure) Start(value, language);
            },
            () =>
            {
                if (MessageBox.Show(prompt, "Remove the saved API key from this computer?", "Gemini Floating Ball", MessageBoxButtons.OKCancel) != DialogResult.OK) return;
                try
                {
                    if (File.Exists(settingsFile)) File.Delete(settingsFile);
                    prompt.Close();
                }
                catch
                {
                    MessageBox.Show(prompt, "Failed to remove key. Check storage permissions.", "Gemini Floating Ball");
                }
            });

        using (prompt)
        {
            prompt.ShowDialog();
        }
    }

    static void SaveSettings(string key, string language)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(settingsFile));
        byte[] raw = Encoding.UTF8.GetBytes(language + "\n" + key);
        try
        {
            byte[] encrypted = ProtectedData.Protect(raw, null, DataProtectionScope.CurrentUser);
            string temp = settingsFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(temp, encrypted);
                if (File.Exists(settingsFile)) File.Replace(temp, settingsFile, null);
                else File.Move(temp, settingsFile);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        finally { Array.Clear(raw, 0, raw.Length); }
    }

    static void Start(string key, string target)
    {
        var view = new LiveCaptions();
        current = view;
        view.Show();
        view.Connect(key, target);
    }

    public static int RenderUiPreview(string outPath)
    {
        Application.EnableVisualStyles();
        using (var cap = new LiveCaptions())
        using (var dlg = CreateSettingsDialog(true, "preview-saved", AppConfig.TargetLang, null, null))
        {
            cap.status.Text = "Listening to system audio";
            cap.original.Text = "La reunion se ha trasladado del jueves al viernes por la tarde.";
            cap.translation.Text = "The meeting has been moved from Thursday to Friday afternoon.";
            cap.LayoutCaptions();

            using (var bmpCap = NeonGlassPainter.CaptureFormOffscreen(cap))
            using (var bmpDlg = NeonGlassPainter.CaptureFormOffscreen(dlg))
            {
                int outW = Math.Max(bmpCap.Width, bmpDlg.Width) + 56;
                int outH = bmpCap.Height + bmpDlg.Height + 76;
                using (var canvas = new Bitmap(outW, outH))
                using (var g = Graphics.FromImage(canvas))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Color c1 = NeonGlassPainter.IsLightTheme ? Color.FromArgb(0xDF, 0xE7, 0xF2) : Color.FromArgb(0x09, 0x0D, 0x18);
                    Color c2 = NeonGlassPainter.IsLightTheme ? Color.FromArgb(0xED, 0xF2, 0xF9) : Color.FromArgb(0x11, 0x1A, 0x2E);
                    using (var bg = new LinearGradientBrush(new Point(0, 0), new Point(outW, outH), c1, c2))
                    {
                        g.FillRectangle(bg, 0, 0, outW, outH);
                    }
                    int cx1 = (outW - bmpCap.Width) / 2, cy1 = 24;
                    using (var clip1 = NeonGlassPainter.RoundRect(new RectangleF(cx1, cy1, bmpCap.Width, bmpCap.Height), 16f))
                    {
                        g.SetClip(clip1); g.DrawImageUnscaled(bmpCap, cx1, cy1); g.ResetClip();
                    }
                    int cx2 = (outW - bmpDlg.Width) / 2, cy2 = bmpCap.Height + 52;
                    using (var clip2 = NeonGlassPainter.RoundRect(new RectangleF(cx2, cy2, bmpDlg.Width, bmpDlg.Height), 16f))
                    {
                        g.SetClip(clip2); g.DrawImageUnscaled(bmpDlg, cx2, cy2); g.ResetClip();
                    }
                    string dir = Path.GetDirectoryName(outPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    canvas.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
                }
            }
        }
        return 0;
    }

    LiveCaptions()
    {
        Text = "Gemini Live Captions";
        TopMost = true; ShowInTaskbar = false; FormBorderStyle = FormBorderStyle.None;
        DoubleBuffered = true;
        BackColor = NeonGlassPainter.BgTop; ForeColor = NeonGlassPainter.TextPrimary;
        ClientSize = new Size(784, 168);
        Opacity = 0.96;
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Width = Math.Min(Width, area.Width - 24);
        Location = new Point(area.Left + (area.Width - Width) / 2, area.Bottom - Height - 32);

        int closeW = 72, sizeW = 102, toggleW = 116, expandW = 88;
        int closeLeft = Width - closeW - 16;
        int sizeLeft = closeLeft - sizeW - 8;
        int toggleLeft = sizeLeft - toggleW - 8;
        int expandLeft = toggleLeft - expandW - 8;

        status.SetBounds(46, 11, Math.Max(140, expandLeft - 56), 24);
        status.UseMnemonic = false;
        status.Text = "Connecting to Gemini...";
        status.ForeColor = NeonGlassPainter.TextPrimary;
        status.BackColor = Color.Transparent;
        status.Font = new Font("Segoe UI", 10f);

        var expand = new NeonCapsuleButton("History", "expand", true, false) { Top = 9, Left = expandLeft, Width = expandW, Height = 28 };
        expand.Click += (s, e) => ShowHistory();
        var toggle = new NeonCapsuleButton("Hide Source", "eye", false, false) { Top = 9, Left = toggleLeft, Width = toggleW, Height = 28 };
        toggle.Click += (s, e) => { showSource = !showSource; toggle.Text = showSource ? "Hide Source" : "Show Source"; toggle.Invalidate(); LayoutCaptions(); };
        var size = new NeonCapsuleButton("Aa Size M", "font", false, false) { Top = 9, Left = sizeLeft, Width = sizeW, Height = 28 };
        size.Click += (s, e) =>
        {
            fontSize = fontSize == 14 ? 17 : fontSize == 17 ? 11 : 14;
            size.Text = fontSize == 17 ? "Aa Size L" : fontSize == 11 ? "Aa Size S" : "Aa Size M";
            size.Invalidate();
            SetFonts();
            LayoutCaptions();
        };
        var close = new NeonCapsuleButton("Stop", "stop", false, true) { Top = 9, Left = closeLeft, Width = closeW, Height = 28 };
        close.Click += (s, e) => Close();

        sourceName.Text = "Src"; targetName.Text = "Trn";
        sourceName.ForeColor = NeonGlassPainter.TextSecondary;
        targetName.ForeColor = NeonGlassPainter.TextSecondary;
        sourceName.BackColor = targetName.BackColor = NeonGlassPainter.CardBg;
        original.BackColor = translation.BackColor = NeonGlassPainter.CardBg;
        sourceName.Font = targetName.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        original.ForeColor = NeonGlassPainter.TextSecondary;
        translation.ForeColor = NeonGlassPainter.TextPrimary;
        original.UseMnemonic = translation.UseMnemonic = false;
        original.AutoEllipsis = translation.AutoEllipsis = true;
        SetFonts();

        Controls.AddRange(new Control[] { status, expand, toggle, size, close, sourceName, targetName, original, translation });
        foreach (Control control in new Control[] { this, status, sourceName, targetName, original, translation })
        {
            control.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) drag = Point.Subtract(Cursor.Position, new Size(Location)); };
            control.MouseMove += (s, e) => { if (e.Button == MouseButtons.Left) Location = Point.Subtract(Cursor.Position, new Size(drag)); };
        }
        FormClosed += (s, e) => { Stop(); if (history != null && !history.IsDisposed) history.Close(); };
        LayoutCaptions();
    }

    void UpdateRoundRegion()
    {
        using (var path = NeonGlassPainter.RoundRect(new RectangleF(0, 0, Width, Height), 16f))
        {
            var old = Region;
            Region = new Region(path);
            if (old != null) old.Dispose();
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateRoundRegion();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        NeonGlassPainter.PaintGlassSurface(e.Graphics, Width, Height, 16f);
        NeonGlassPainter.DrawMiniStar(e.Graphics, new RectangleF(18f, 13f, 20f, 20f));
        NeonGlassPainter.DrawDivider(e.Graphics, 16f, 46f, Width - 16f);
        if (showSource && sourceCardRect.Height > 4) NeonGlassPainter.DrawRowCard(e.Graphics, sourceCardRect, NeonGlassPainter.AccentBlue);
        if (targetCardRect.Height > 4) NeonGlassPainter.DrawRowCard(e.Graphics, targetCardRect, NeonGlassPainter.AccentGreen);
    }

    void ShowHistory()
    {
        if (history != null && !history.IsDisposed) { history.Activate(); return; }
        history = new Form
        {
            Text = "Gemini Caption History",
            ClientSize = new Size(660, 460),
            StartPosition = FormStartPosition.CenterScreen,
            BackColor = NeonGlassPainter.BgTop,
            ForeColor = NeonGlassPainter.TextPrimary,
            ShowInTaskbar = false
        };
        var accentTop = new Panel { Dock = DockStyle.Top, Height = 2 };
        accentTop.Paint += (s, pe) => { using (var br = NeonGlassPainter.CreateRainbowBrush(new RectangleF(0, 0, accentTop.Width, 2), 235)) pe.Graphics.FillRectangle(br, 0, 0, accentTop.Width, 2); };
        historyText = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = NeonGlassPainter.BgTop,
            ForeColor = NeonGlassPainter.TextPrimary,
            Font = new Font("Segoe UI", 11f),
            BorderStyle = BorderStyle.None,
            DetectUrls = false,
            Text = transcript.ToString()
        };
        var pad = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14), BackColor = NeonGlassPainter.BgTop };
        pad.Controls.Add(historyText);
        history.Controls.Add(pad);
        history.Controls.Add(accentTop);
        history.Show(this);
        historyText.SelectionStart = historyText.TextLength;
        historyText.ScrollToCaret();
    }

    void Remember(string source, string target)
    {
        string pair = source + Environment.NewLine + target + Environment.NewLine + Environment.NewLine;
        transcript.Append(pair);
        if (historyText != null && !historyText.IsDisposed)
        {
            int selection = historyText.SelectionStart, length = historyText.SelectionLength;
            bool following = selection == historyText.TextLength;
            historyText.AppendText(pair);
            if (following) historyText.ScrollToCaret();
            else historyText.Select(selection, length);
        }
    }

    Font sourceFont, targetFont;
    void SetFonts()
    {
        var oldSource = sourceFont; var oldTarget = targetFont;
        sourceFont = new Font("Segoe UI", fontSize - 2);
        targetFont = new Font("Segoe UI", fontSize, FontStyle.Bold);
        original.Font = sourceFont; translation.Font = targetFont;
        if (oldSource != null) oldSource.Dispose();
        if (oldTarget != null) oldTarget.Dispose();
    }

    void LayoutCaptions()
    {
        original.Visible = sourceName.Visible = showSource;
        int cardLeft = 16, cardWidth = Width - 32;
        int textWidth = cardWidth - 76, y = 56;
        if (showSource)
        {
            int cardH = PlaceLineCard(sourceName, original, cardLeft, y, cardWidth, textWidth);
            sourceCardRect = new RectangleF(cardLeft, y, cardWidth, cardH);
            y += cardH + 8;
        }
        else
        {
            sourceCardRect = RectangleF.Empty;
        }
        int targetH = PlaceLineCard(targetName, translation, cardLeft, y, cardWidth, textWidth);
        targetCardRect = new RectangleF(cardLeft, y, cardWidth, targetH);
        int bottom = y + targetH + 16;
        var area = Screen.FromPoint(new Point(Left + Width / 2, Top + Height / 2)).WorkingArea;
        int wanted = Math.Min(bottom, area.Height);
        if (wanted != Height)
        {
            int oldBottom = Bottom;
            Height = wanted;
            Top = Math.Max(area.Top, Math.Min(oldBottom - wanted, area.Bottom - wanted));
        }
        UpdateRoundRegion();
        Invalidate();
    }

    static int PlaceLineCard(Label name, Label line, int cardLeft, int y, int cardWidth, int textWidth)
    {
        int textH = TextRenderer.MeasureText(line.Text.Length == 0 ? "Ag" : line.Text, line.Font,
            new Size(textWidth, 1000), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + 4;
        textH = Math.Min(textH, Math.Max(26, line.Font.Height * 3 + 4));
        int cardH = Math.Max(36, textH + 14);
        name.SetBounds(cardLeft + 20, y + (cardH - 20) / 2, 40, 20);
        line.SetBounds(cardLeft + 64, y + (cardH - textH) / 2, textWidth, textH);
        return cardH;
    }

    static string ResolveNodeExe()
    {
        string[] candidates = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "nodejs", "node.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "nodejs", "node.exe")
        };
        foreach (string p in candidates)
        {
            if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p;
        }
        return "node";
    }

    void Connect(string key, string target)
    {
        try
        {
            string directory = AppDomain.CurrentDomain.BaseDirectory;
            if (!File.Exists(Path.Combine(directory, "LiveCaptionsWorker.cjs")))
                directory = Path.Combine(directory, "SelectionHelper");
            if (!File.Exists(Path.Combine(directory, "LiveCaptionsWorker.cjs")))
                throw new FileNotFoundException();
            var info = new ProcessStartInfo(ResolveNodeExe(), "LiveCaptionsWorker.cjs")
            {
                WorkingDirectory = directory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                StandardOutputEncoding = Encoding.UTF8
            };
            worker = Process.Start(info);
            byte[] config = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(new { key = key, target = target }) + "\n");
            worker.StandardInput.BaseStream.Write(config, 0, config.Length);
            worker.StandardInput.BaseStream.Flush();
            worker.OutputDataReceived += (s, e) =>
            {
                if (stopped || IsDisposed) return;
                try { BeginInvoke((Action)(() => Receive(e.Data))); } catch (InvalidOperationException) { }
            };
            worker.BeginOutputReadLine();
        }
        catch
        {
            status.Text = "Failed to start caption service (requires Node.js 22+)";
            Stop();
        }
    }

    void Receive(string line)
    {
        if (stopped) return;
        if (line == null) { status.Text = "Captions disconnected. Click Stop and restart."; Stop(); return; }
        var eventData = new JavaScriptSerializer().Deserialize<CaptionEvent>(line);
        if (eventData == null) return;
        if (eventData.kind == "ready")
        {
            status.Text = eventData.text;
            new Thread(ReadAudio) { IsBackground = true }.Start();
        }
        else if (eventData.kind == "source" || eventData.kind == "target") AddCaption(eventData);
        else if (eventData.kind == "error") { status.Text = eventData.text; Stop(); }
        else status.Text = eventData.text;
    }

    void AddCaption(CaptionEvent part)
    {
        if (part.kind == "source") Collect(ref sourcePending, sourceLines, part.text, part.finished);
        else Collect(ref targetPending, targetLines, part.text, part.finished);
        while (sourceLines.Count > 0 && targetLines.Count > 0)
        {
            pairedSource = sourceLines.Dequeue();
            pairedTarget = targetLines.Dequeue();
            Remember(pairedSource, pairedTarget);
        }
        string nextSource = sourceLines.Count > 0 ? sourceLines.Peek() : sourcePending.Trim();
        string nextTarget = targetLines.Count > 0 ? targetLines.Peek() : targetPending.Trim();
        if (nextSource.Length > 0 && (nextTarget.Length > 0 || pairedSource.Length == 0))
        {
            original.Text = nextSource;
            translation.Text = nextTarget.Length == 0 ? "..." : nextTarget;
        }
        else
        {
            original.Text = pairedSource;
            translation.Text = pairedTarget;
        }
        LayoutCaptions();
    }

    static void Collect(ref string pending, Queue<string> lines, string tail, bool finished)
    {
        pending += tail;
        var match = sentenceEnd.Match(pending);
        while (match.Success)
        {
            int end = match.Index + match.Length;
            lines.Enqueue(pending.Substring(0, end).Trim());
            pending = pending.Substring(end);
            match = sentenceEnd.Match(pending);
        }
        if (finished && !string.IsNullOrWhiteSpace(pending)) { lines.Enqueue(pending.Trim()); pending = ""; }
        if (lines.Count > 8) lines.Dequeue();
        if (pending.Length > 6000) pending = "";
    }

    void ReadAudio()
    {
        try
        {
            Stream pipe = worker.StandardInput.BaseStream;
            Loopback.Run(() => stopped, audio =>
            {
                byte[] packet = Encoding.ASCII.GetBytes("{\"audio\":\"" + Convert.ToBase64String(audio) + "\"}\n");
                pipe.Write(packet, 0, packet.Length); pipe.Flush();
            });
        }
        catch
        {
            if (!stopped) try { BeginInvoke((Action)(() => { status.Text = "Cannot capture system audio or connection lost"; Stop(); })); } catch (InvalidOperationException) { }
        }
    }

    void Stop()
    {
        stopped = true;
        if (worker != null) try { worker.StandardInput.Close(); } catch { }
    }

    sealed class CaptionEvent { public string kind { get; set; } public string text { get; set; } public bool finished { get; set; } }
}

static class Loopback
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnum { void Unused(); void GetDefaultAudioEndpoint(int flow, int role, out IDevice device); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice { void Activate(ref Guid iid, int context, IntPtr paramsPtr, [MarshalAs(UnmanagedType.IUnknown)] out object obj); }
    [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudio
    {
        void Initialize(int mode, int flags, long duration, long period, IntPtr format, IntPtr session);
        void GetBufferSize(out uint size);
        void GetStreamLatency(out long latency);
        void GetCurrentPadding(out uint size);
        void IsFormatSupported(int mode, IntPtr format, out IntPtr closest);
        void GetMixFormat(out IntPtr format);
        void GetDevicePeriod(out long normal, out long minimum);
        void Start(); void Stop(); void Reset();
        void SetEventHandle(IntPtr handle);
        void GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }
    [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ICapture
    {
        void GetBuffer(out IntPtr data, out uint frames, out int flags, out ulong position, out ulong timestamp);
        void ReleaseBuffer(uint frames);
        void GetNextPacketSize(out uint frames);
    }
    static void Release(object o) { if (o != null) Marshal.ReleaseComObject(o); }
    public static void Run(Func<bool> stopping, Action<byte[]> send)
    {
        IEnum enumerator = null; IDevice device = null; IAudio client = null; ICapture capture = null;
        IntPtr format = IntPtr.Zero; bool running = false;
        try
        {
            enumerator = (IEnum)new Enumerator();
            enumerator.GetDefaultAudioEndpoint(0, 1, out device);
            Guid audio = typeof(IAudio).GUID;
            object instance;
            device.Activate(ref audio, 23, IntPtr.Zero, out instance);
            client = (IAudio)instance;
            client.GetMixFormat(out format);
            int tag = Marshal.ReadInt16(format), channels = Marshal.ReadInt16(format, 2), rate = Marshal.ReadInt32(format, 4);
            int align = Marshal.ReadInt16(format, 12), bits = Marshal.ReadInt16(format, 14);
            if (tag == 65534 || tag == -2) tag = Marshal.ReadInt32(format, 24);
            bool ieee = tag == 3 && bits == 32;
            if (!ieee && (tag != 1 || (bits != 16 && bits != 24 && bits != 32))) throw new NotSupportedException();
            client.Initialize(0, 0x20000, 1000000, 0, format, IntPtr.Zero);
            Guid stream = typeof(ICapture).GUID;
            client.GetService(ref stream, out instance); capture = (ICapture)instance;
            client.Start(); running = true;
            byte[] output = new byte[3200];
            int count = 0, phase = 0, points = 0;
            double sum = 0;
            while (!stopping())
            {
                uint frames;
                capture.GetNextPacketSize(out frames);
                if (frames == 0) { Thread.Sleep(15); continue; }
                IntPtr buffer; int flags; ulong pos, time;
                capture.GetBuffer(out buffer, out frames, out flags, out pos, out time);
                byte[] block = new byte[checked((int)frames * align)];
                try { if ((flags & 2) == 0) Marshal.Copy(buffer, block, 0, block.Length); }
                finally { capture.ReleaseBuffer(frames); }
                for (int i = 0; i < block.Length && !stopping(); i += align)
                {
                    double average = 0;
                    for (int c = 0; c < channels; c++)
                    {
                        int at = i + c * bits / 8;
                        if (ieee) average += BitConverter.ToSingle(block, at);
                        else if (bits == 16) average += BitConverter.ToInt16(block, at) / 32768.0;
                        else if (bits == 24) average += ((block[at] | block[at + 1] << 8 | (sbyte)block[at + 2] << 16) / 8388608.0);
                        else average += BitConverter.ToInt32(block, at) / 2147483648.0;
                    }
                    sum += average / channels; points++; phase += 16000;
                    if (phase >= rate)
                    {
                        phase -= rate;
                        short sample = (short)(Math.Max(-1, Math.Min(1, sum / points)) * 32767);
                        sum = 0; points = 0; output[count++] = (byte)sample; output[count++] = (byte)(sample >> 8);
                        if (count == output.Length) { send(output); count = 0; }
                    }
                }
            }
        }
        finally
        {
            if (running) try { client.Stop(); } catch { }
            if (format != IntPtr.Zero) Marshal.FreeCoTaskMem(format);
            Release(capture); Release(client); Release(device); Release(enumerator);
        }
    }
}
