package ru.pcdeck.app;

import android.content.Context;
import android.content.res.ColorStateList;
import android.graphics.Color;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.GradientDrawable;
import android.graphics.drawable.LayerDrawable;
import android.graphics.drawable.RippleDrawable;
import android.util.TypedValue;
import android.view.View;
import android.view.ViewGroup;

public final class Ui {
    private Ui() {}

    public static final int BG = 0xFF05070A;
    public static final int SURFACE = 0xFF0D1116;
    public static final int SURFACE2 = 0xFF11161D;
    public static final int FIELD = 0xFF0B0F14;
    public static final int SHEET = 0xFF080B0F;
    public static final int STROKE = 0x13FFFFFF;
    public static final int STROKE2 = 0x24FFFFFF;
    public static final int ACCENT = 0xFF6AD3FF;
    public static final int ACCENT_DARK = 0xFF2E9FE6;
    public static final int ON_ACCENT = 0xFF04121C;
    public static final int TEXT = 0xFFF3F6F8;
    public static final int TEXT_SECONDARY = 0xFF98A3AF;
    public static final int TEXT_MUTED = 0xFF5F6B77;
    public static final int DANGER = 0xFFFF6B6B;
    public static final int AMBER = 0xFFFFC266;
    public static final int LIME = 0xFFA8F06A;

    public static final int[] PALETTE = new int[] {
            0xFF5865F2, 0xFF6366F1, 0xFF7C3AED, 0xFF8B5CF6,
            0xFFEC4899, 0xFFEF4444, 0xFFF97316, 0xFFF59E0B,
            0xFF10B981, 0xFF14B8A6, 0xFF06B6D4, 0xFF0EA5E9,
            0xFF3B82F6, 0xFF64748B
    };

    public static int dp(Context c, float value) {
        return Math.round(TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_DIP, value, c.getResources().getDisplayMetrics()));
    }

    public static GradientDrawable rounded(int fill, float radiusPx) {
        GradientDrawable g = new GradientDrawable();
        g.setShape(GradientDrawable.RECTANGLE);
        g.setColor(fill);
        g.setCornerRadius(radiusPx);
        return g;
    }

    public static GradientDrawable roundedStroke(int fill, float radiusPx, int strokePx, int strokeColor) {
        GradientDrawable g = rounded(fill, radiusPx);
        if (strokePx > 0) g.setStroke(strokePx, strokeColor);
        return g;
    }

    public static GradientDrawable oval(int fill, int strokePx, int strokeColor) {
        GradientDrawable g = new GradientDrawable();
        g.setShape(GradientDrawable.OVAL);
        g.setColor(fill);
        if (strokePx > 0) g.setStroke(strokePx, strokeColor);
        return g;
    }

    public static Drawable iconButtonBg(Context c, boolean active) {
        float radius = dp(c, 14);
        int sw = Math.max(1, dp(c, 1));
        GradientDrawable g;
        if (active) {
            g = roundedStroke(0x1F6AD3FF, radius, sw, 0x8C6AD3FF);
        } else {
            g = roundedStroke(SURFACE, radius, sw, STROKE);
        }
        return new RippleDrawable(ColorStateList.valueOf(0x2EFFFFFF), g, null);
    }

    public static Drawable swatchDrawable(Context c, int color, boolean selected) {
        float radius = dp(c, 8);
        GradientDrawable inner = rounded(color, radius);
        if (!selected) return inner;
        GradientDrawable ring = rounded(Color.WHITE, dp(c, 10));
        LayerDrawable layers = new LayerDrawable(new Drawable[] { ring, inner });
        int inset = Math.max(1, dp(c, 2));
        layers.setLayerInset(1, inset, inset, inset, inset);
        return layers;
    }

    public static Drawable formErrorBg(Context c) {
        GradientDrawable g = roundedStroke(0x14FF6B6B, dp(c, 12), 0, 0);
        g.setStroke(Math.max(1, dp(c, 1)), 0x4DFF6B6B);
        return g;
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
