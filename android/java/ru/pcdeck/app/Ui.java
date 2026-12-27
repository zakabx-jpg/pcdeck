package ru.pcdeck.app;

import android.content.Context;
import android.content.res.ColorStateList;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.LayerDrawable;
import android.graphics.drawable.RippleDrawable;
import android.util.TypedValue;
import android.view.View;
import android.view.ViewGroup;

import java.util.Locale;

public final class Ui {
    private Ui() {}

    public static final String THEME_DEFAULT = "cyan";
    public static final String[] THEMES = new String[] { "cyan", "marathon", "amber", "violet", "crimson" };
    public static final String[] THEME_NAMES = new String[] { "Кибер", "Marathon", "Янтарь", "Неон", "Рубин" };
    public static final String[] THEME_HINTS = new String[] {
            "Точки · моноширинный · округлые формы",
            "Сканирование · узкий шрифт · срезы",
            "CRT · шрифт с засечками · капсулы",
            "Ретро-сетка · тонкий шрифт · трубки",
            "Угли · тяжёлый шрифт · гранёные углы"
    };
    public static final int[] THEME_ACCENTS = new int[] { 0xFF6AD3FF, 0xFFC2FE0B, 0xFFFFB454, 0xFFC08BFF, 0xFFFF5C7E };

    public static final int SHAPE_ROUND = 0;
    public static final int SHAPE_CHAMFER = 1;
    public static final int SHAPE_PILL = 2;
    public static final int SHAPE_TUBE = 3;
    public static final int SHAPE_OCT = 4;

    public static final int BTN_ACCENT = 0;
    public static final int BTN_OUTLINE = 1;
    public static final int BTN_GHOST = 2;
    public static final int BTN_DANGER = 3;
    public static final int BTN_AMBER = 4;

    public static int BG = 0xFF05070A;
    public static int SURFACE = 0xFF0D1116;
    public static int SURFACE2 = 0xFF11161D;
    public static int FIELD = 0xFF0B0F14;
    public static int SHEET = 0xFF080B0F;
    public static int POPUP = 0xFF0E1217;
    public static int DIM = 0xFF3A4450;
    public static int LOG_BG = 0xFF06090D;
    public static int TILE_HI = 0xFF10151B;
    public static int TILE_LO = 0xFF0A0D11;
    public static final int STROKE = 0x13FFFFFF;
    public static final int STROKE2 = 0x24FFFFFF;
    public static int ACCENT = 0xFF6AD3FF;
    public static int ACCENT_DARK = 0xFF2E9FE6;
    public static int ACCENT_LIGHT = 0xFF8FE2FF;
    public static int ACCENT_MID = 0xFF56C3F6;
    public static int ON_ACCENT = 0xFF04121C;
    public static int TEXT = 0xFFF3F6F8;
    public static int TEXT_SECONDARY = 0xFF98A3AF;
    public static int TEXT_MUTED = 0xFF5F6B77;
    public static int GLOW = 0xFF40A0FF;
    public static int BRIGHT = 0xFFF6FAFF;
    public static final int DANGER = 0xFFFF6B6B;
    public static final int AMBER = 0xFFFFC266;
    public static final int LIME = 0xFFA8F06A;

    public static int SHAPE = SHAPE_ROUND;
    public static String BACKDROP = "dots";
    public static String FONT_FAMILY = "monospace";
    public static float DENSITY = 1f;

    private static Typeface tfRegular;
    private static Typeface tfBold;
    private static String tfRegularTheme;
    private static String tfBoldTheme;

    public static final int[] PALETTE = new int[] {
            0xFF5865F2, 0xFF6366F1, 0xFF7C3AED, 0xFF8B5CF6,
            0xFFEC4899, 0xFFEF4444, 0xFFF97316, 0xFFF59E0B,
            0xFF10B981, 0xFF14B8A6, 0xFF06B6D4, 0xFF0EA5E9,
            0xFF3B82F6, 0xFF64748B
    };

    private static String themeId = THEME_DEFAULT;

    public static String normalizeTheme(String id) {
        if (id != null) {
            String t = id.trim().toLowerCase(Locale.US);
            for (String known : THEMES) {
                if (known.equals(t)) return t;
            }
        }
        return THEME_DEFAULT;
    }

    public static String themeId() {
        return themeId;
    }

    public static String themeFontFamily(String id) {
        String t = normalizeTheme(id);
        if ("marathon".equals(t)) return "sans-serif-condensed";
        if ("amber".equals(t)) return "serif";
        if ("violet".equals(t)) return "sans-serif-light";
        if ("crimson".equals(t)) return "sans-serif-black";
        return "monospace";
    }

    public static void setDensity(Context c) {
        if (c != null) DENSITY = c.getResources().getDisplayMetrics().density;
    }

    public static int styleRes(String id) {
        String t = normalizeTheme(id);
        if ("marathon".equals(t)) return R.style.AppTheme_Marathon;
        if ("amber".equals(t)) return R.style.AppTheme_Amber;
        if ("violet".equals(t)) return R.style.AppTheme_Violet;
        if ("crimson".equals(t)) return R.style.AppTheme_Crimson;
        return R.style.AppTheme;
    }

    public static void applyTheme(String id) {
        String t = normalizeTheme(id);
        themeId = t;
        BG = 0xFF05070A;
        SURFACE = 0xFF0D1116;
        SURFACE2 = 0xFF11161D;
        FIELD = 0xFF0B0F14;
        SHEET = 0xFF080B0F;
        POPUP = 0xFF0E1217;
        DIM = 0xFF3A4450;
        LOG_BG = 0xFF06090D;
        TILE_HI = 0xFF10151B;
        TILE_LO = 0xFF0A0D11;
        ACCENT = 0xFF6AD3FF;
        ACCENT_DARK = 0xFF2E9FE6;
        ACCENT_LIGHT = 0xFF8FE2FF;
        ACCENT_MID = 0xFF56C3F6;
        ON_ACCENT = 0xFF04121C;
        TEXT = 0xFFF3F6F8;
        TEXT_SECONDARY = 0xFF98A3AF;
        TEXT_MUTED = 0xFF5F6B77;
        GLOW = 0xFF40A0FF;
        BRIGHT = 0xFFF6FAFF;
        if ("marathon".equals(t)) {
            BG = 0xFF050805;
            SURFACE = 0xFF0A120B;
            SURFACE2 = 0xFF0E180F;
            FIELD = 0xFF071008;
            SHEET = 0xFF060C07;
            POPUP = 0xFF0B150D;
            DIM = 0xFF324232;
            LOG_BG = 0xFF050A06;
            TILE_HI = 0xFF0B150C;
            TILE_LO = 0xFF071009;
            ACCENT = 0xFFC2FE0B;
            ACCENT_DARK = 0xFF74B008;
            ACCENT_LIGHT = 0xFFD6FE59;
            ACCENT_MID = 0xFFA8E40A;
            ON_ACCENT = 0xFF111A00;
            TEXT = 0xFFEDF6E4;
            TEXT_SECONDARY = 0xFF93A98E;
            TEXT_MUTED = 0xFF5E715C;
            GLOW = 0xFF96DC28;
            BRIGHT = 0xFFF2FFD9;
        } else if ("amber".equals(t)) {
            BG = 0xFF0A0705;
            SURFACE = 0xFF120E0A;
            SURFACE2 = 0xFF17120D;
            FIELD = 0xFF0E0B07;
            SHEET = 0xFF0B0805;
            POPUP = 0xFF18130E;
            DIM = 0xFF4A4034;
            LOG_BG = 0xFF0C0906;
            TILE_HI = 0xFF16110C;
            TILE_LO = 0xFF0C0906;
            ACCENT = 0xFFFFB454;
            ACCENT_DARK = 0xFFD97B1A;
            ACCENT_LIGHT = 0xFFFFCC8B;
            ACCENT_MID = 0xFFF2A141;
            ON_ACCENT = 0xFF1C0F02;
            TEXT = 0xFFFAF3E8;
            TEXT_SECONDARY = 0xFFB3A48F;
            TEXT_MUTED = 0xFF7A6C58;
            GLOW = 0xFFFF963C;
            BRIGHT = 0xFFFFF6E6;
        } else if ("violet".equals(t)) {
            BG = 0xFF07050E;
            SURFACE = 0xFF0E0B18;
            SURFACE2 = 0xFF13101F;
            FIELD = 0xFF0B0914;
            SHEET = 0xFF080611;
            POPUP = 0xFF141120;
            DIM = 0xFF453C52;
            LOG_BG = 0xFF090713;
            TILE_HI = 0xFF120F1E;
            TILE_LO = 0xFF090712;
            ACCENT = 0xFFC08BFF;
            ACCENT_DARK = 0xFF8B4DE0;
            ACCENT_LIGHT = 0xFFD4B0FF;
            ACCENT_MID = 0xFFAF77F5;
            ON_ACCENT = 0xFF120622;
            TEXT = 0xFFF3EEFA;
            TEXT_SECONDARY = 0xFFA79BB8;
            TEXT_MUTED = 0xFF6E6380;
            GLOW = 0xFF9664FF;
            BRIGHT = 0xFFF5EEFF;
        } else if ("crimson".equals(t)) {
            BG = 0xFF0C0507;
            SURFACE = 0xFF140A0D;
            SURFACE2 = 0xFF1A0D11;
            FIELD = 0xFF10080A;
            SHEET = 0xFF0D0608;
            POPUP = 0xFF1B0E12;
            DIM = 0xFF4D3A40;
            LOG_BG = 0xFF0E0709;
            TILE_HI = 0xFF180C10;
            TILE_LO = 0xFF0E070A;
            ACCENT = 0xFFFF5C7E;
            ACCENT_DARK = 0xFFD6305A;
            ACCENT_LIGHT = 0xFFFF90A7;
            ACCENT_MID = 0xFFF14D72;
            ON_ACCENT = 0xFF1E040B;
            TEXT = 0xFFFBF0F2;
            TEXT_SECONDARY = 0xFFB79AA1;
            TEXT_MUTED = 0xFF7E6268;
            GLOW = 0xFFFF466E;
            BRIGHT = 0xFFFFEEF2;
        }
        if ("marathon".equals(t)) {
            SHAPE = SHAPE_CHAMFER;
            BACKDROP = "scan";
        } else if ("amber".equals(t)) {
            SHAPE = SHAPE_PILL;
            BACKDROP = "crt";
        } else if ("violet".equals(t)) {
            SHAPE = SHAPE_TUBE;
            BACKDROP = "grid";
        } else if ("crimson".equals(t)) {
            SHAPE = SHAPE_OCT;
            BACKDROP = "embers";
        } else {
            SHAPE = SHAPE_ROUND;
            BACKDROP = "dots";
        }
        FONT_FAMILY = themeFontFamily(t);
    }

    public static int alpha(int color, int a) {
        return (color & 0x00FFFFFF) | ((a & 0xFF) << 24);
    }

    public static int dp(Context c, float value) {
        setDensity(c);
        return Math.round(TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_DIP, value, c.getResources().getDisplayMetrics()));
    }

    public static Typeface typeface() {
        if (tfRegular == null || !themeId.equals(tfRegularTheme)) {
            try {
                tfRegular = Typeface.create(FONT_FAMILY, Typeface.NORMAL);
            } catch (Exception e) {
                tfRegular = Typeface.MONOSPACE;
            }
            tfRegularTheme = themeId;
        }
        return tfRegular;
    }

    public static Typeface typefaceBold() {
        if (tfBold == null || !themeId.equals(tfBoldTheme)) {
            try {
                tfBold = Typeface.create(FONT_FAMILY, Typeface.BOLD);
            } catch (Exception e) {
                tfBold = Typeface.DEFAULT_BOLD;
            }
            tfBoldTheme = themeId;
        }
        return tfBold;
    }

    private static Drawable ripple(int color, Drawable content) {
        return new RippleDrawable(ColorStateList.valueOf(color), content, null);
    }

    public static Drawable rounded(int fill, float radiusPx) {
        return new DeckBg(radiusPx, fill);
    }

    public static Drawable roundedStroke(int fill, float radiusPx, int strokePx, int strokeColor) {
        DeckBg g = new DeckBg(radiusPx, fill);
        if (strokePx > 0) g.stroke(strokePx, strokeColor);
        return g;
    }

    public static Drawable buttonBg(Context c, int kind) {
        float radius = dp(c, 14);
        int sw = Math.max(1, dp(c, 1));
        DeckBg g;
        int rippleColor = 0x3DFFFFFF;
        int cut = alpha(ACCENT, 200);
        int ring = alpha(ACCENT, 80);
        if (kind == BTN_ACCENT) {
            g = new DeckBg(radius, ACCENT_MID).gradient(ACCENT_LIGHT, ACCENT_MID);
            cut = alpha(ON_ACCENT, 190);
            ring = alpha(ON_ACCENT, 90);
        } else if (kind == BTN_DANGER) {
            g = new DeckBg(radius, 0xFFF25C5C).gradient(0xFFFF9B9B, 0xFFF25C5C);
            cut = alpha(0xFF1C0404, 190);
            ring = alpha(0xFF1C0404, 90);
        } else if (kind == BTN_AMBER) {
            g = new DeckBg(radius, 0xFFF5A623).gradient(0xFFFFD48F, 0xFFF5A623);
            cut = alpha(0xFF1C1204, 190);
            ring = alpha(0xFF1C1204, 90);
        } else if (kind == BTN_GHOST) {
            int stroke = SHAPE == SHAPE_TUBE ? alpha(ACCENT, 0x80) : STROKE2;
            g = new DeckBg(radius, 0).stroke(sw, stroke);
            rippleColor = 0x26FFFFFF;
        } else {
            g = new DeckBg(radius, FIELD).stroke(sw, STROKE2);
            rippleColor = 0x2EFFFFFF;
        }
        g.decorate(cut, ring);
        return ripple(rippleColor, g);
    }

    public static Drawable iconButtonBg(Context c, boolean active) {
        float radius = dp(c, 14);
        int sw = Math.max(1, dp(c, 1));
        DeckBg g = new DeckBg(radius, active ? alpha(ACCENT, 0x1F) : SURFACE)
                .stroke(sw, active ? alpha(ACCENT, 0x8C) : STROKE)
                .decorate(alpha(ACCENT, 200), alpha(ACCENT, 80));
        return ripple(0x2EFFFFFF, g);
    }

    public static Drawable smallIconButtonBg(Context c) {
        float radius = dp(c, 12);
        int sw = Math.max(1, dp(c, 1));
        DeckBg g = new DeckBg(radius, SURFACE)
                .stroke(sw, STROKE)
                .decorate(alpha(ACCENT, 200), alpha(ACCENT, 80));
        return ripple(0x2EFFFFFF, g);
    }

    public static Drawable bannerEditBg(Context c) {
        float radius = dp(c, 15);
        int sw = Math.max(1, dp(c, 1));
        return new DeckBg(radius, SURFACE)
                .tint(alpha(ACCENT, 0x14), alpha(ACCENT, 0x05))
                .stroke(sw, alpha(ACCENT, 0x52))
                .decorate(alpha(ACCENT, 200), alpha(ACCENT, 90));
    }

    public static Drawable offlineBannerBg(Context c) {
        float radius = dp(c, 15);
        int sw = Math.max(1, dp(c, 1));
        DeckBg g = new DeckBg(radius, SURFACE)
                .tint(alpha(AMBER, 0x12), alpha(AMBER, 0x04))
                .stroke(sw, alpha(AMBER, 0x4D))
                .decorate(alpha(ACCENT, 200), alpha(ACCENT, 70));
        return ripple(0x22FFFFFF, g);
    }

    public static Drawable glyphBg(Context c, int color) {
        return roundedStroke(alpha(color, 0x1A), dp(c, 7), Math.max(1, dp(c, 1)), alpha(color, 0x66));
    }

    public static Drawable glyphAzureBg(Context c) {
        return glyphBg(c, ACCENT);
    }

    public static Drawable inputBg(Context c) {
        return new DeckBg(dp(c, 14), FIELD).stroke(Math.max(1, dp(c, 1)), STROKE2);
    }

    public static Drawable popupBg(Context c) {
        return new DeckBg(dp(c, 14), POPUP).stroke(Math.max(1, dp(c, 1)), STROKE2);
    }

    public static Drawable sheetBg(Context c) {
        int sw = Math.max(1, dp(c, 1));
        return new DeckBg(dp(c, 26), SHEET)
                .asSheet()
                .stroke(sw, STROKE)
                .decorate(alpha(ACCENT, 200), alpha(ACCENT, 70));
    }

    public static Drawable tileAddBg(Context c) {
        DeckBg g = new DeckBg(dp(c, 20), 0x04FFFFFF)
                .stroke(Math.max(1f, 1.5f * DENSITY), 0x2EFFFFFF)
                .dashed(dp(c, 6), dp(c, 4));
        return ripple(0x22FFFFFF, g);
    }

    public static Drawable swatchDrawable(Context c, int color, boolean selected) {
        Drawable inner = rounded(color, dp(c, 8));
        if (!selected) return inner;
        Drawable ring = rounded(Color.WHITE, dp(c, 10));
        LayerDrawable layers = new LayerDrawable(new Drawable[] { ring, inner });
        int inset = Math.max(1, dp(c, 2));
        layers.setLayerInset(1, inset, inset, inset, inset);
        return layers;
    }

    public static Drawable formErrorBg(Context c) {
        return roundedStroke(0x14FF6B6B, dp(c, 12), Math.max(1, dp(c, 1)), 0x4DFF6B6B);
    }

    public static int lighten(int color, float amount) {
        int r = Color.red(color);
        int g = Color.green(color);
        int b = Color.blue(color);
        r = Math.min(255, Math.round(r + (255 - r) * amount));
        g = Math.min(255, Math.round(g + (255 - g) * amount));
        b = Math.min(255, Math.round(b + (255 - b) * amount));
        return Color.rgb(r, g, b);
    }

    public static int darken(int color, float amount) {
        float k = 1f - amount;
        int r = Math.max(0, Math.round(Color.red(color) * k));
        int g = Math.max(0, Math.round(Color.green(color) * k));
        int b = Math.max(0, Math.round(Color.blue(color) * k));
        return Color.rgb(r, g, b);
    }

    public static void setMargins(View v, int left, int top, int right, int bottom) {
        ViewGroup.LayoutParams lp = v.getLayoutParams();
        if (lp instanceof ViewGroup.MarginLayoutParams) {
            ((ViewGroup.MarginLayoutParams) lp).setMargins(left, top, right, bottom);
            v.setLayoutParams(lp);
        }
    }
}
