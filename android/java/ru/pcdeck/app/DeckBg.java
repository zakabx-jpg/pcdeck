package ru.pcdeck.app;

import android.graphics.Canvas;
import android.graphics.ColorFilter;
import android.graphics.DashPathEffect;
import android.graphics.LinearGradient;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.PixelFormat;
import android.graphics.Rect;
import android.graphics.RectF;
import android.graphics.Shader;
import android.graphics.drawable.Drawable;

public class DeckBg extends Drawable {
    private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path path = new Path();

    private float radius;
    private int fillColor;
    private boolean hasGradient;
    private int gradTop;
    private int gradBottom;
    private boolean hasTint;
    private int tintTop;
    private int tintBottom;
    private float strokeWidth;
    private int strokeColor;
    private boolean dashed;
    private float dash;
    private float gap;
    private int cutColor;
    private int ringColor;
    private boolean sheetMode;

    public DeckBg(float radiusPx, int fill) {
        radius = radiusPx;
        fillColor = fill;
    }

    DeckBg gradient(int top, int bottom) {
        hasGradient = true;
        gradTop = top;
        gradBottom = bottom;
        return this;
    }

    DeckBg tint(int top, int bottom) {
        hasTint = true;
        tintTop = top;
        tintBottom = bottom;
        return this;
    }

    DeckBg stroke(float widthPx, int color) {
        strokeWidth = widthPx;
        strokeColor = color;
        return this;
    }

    DeckBg dashed(float dashPx, float gapPx) {
        dashed = true;
        dash = dashPx;
        gap = gapPx;
        return this;
    }

    DeckBg asSheet() {
        sheetMode = true;
        return this;
    }

    DeckBg decorate(int cut, int ring) {
        cutColor = cut;
        ringColor = ring;
        return this;
    }

    private static float dense() {
        return Ui.DENSITY > 0f ? Ui.DENSITY : 1f;
    }

    static float cutOf(float w, float h, float radiusPx) {
        float d = dense();
        float cut;
        if (h <= 48f * d) cut = Math.min(w * 0.4f, Math.max(5f * d, h * 0.30f));
        else cut = Math.max(4f * d, Math.min(radiusPx * 0.92f, Math.min(w, h) * 0.28f));
        float cap = Math.min(w, h) * 0.45f;
        if (cut > cap) cut = cap;
        return Math.max(0f, cut);
    }

    private static float sheetCut(float w, float h) {
        float cap = Math.min(w, h) * 0.45f;
        return Math.min(18f * dense(), cap);
    }

    public static void pathFor(Path p, float l, float t, float w, float h, float radiusPx, boolean sheetMode) {
        p.reset();
        if (w <= 0f || h <= 0f) return;
        float r = l + w;
        float b = t + h;
        float d = dense();
        int shape = Ui.SHAPE;
        if (shape == Ui.SHAPE_CHAMFER || shape == Ui.SHAPE_OCT) {
            float c = sheetMode ? sheetCut(w, h) : cutOf(w, h, radiusPx);
            if (c <= 0.01f) {
                p.addRect(l, t, r, b, Path.Direction.CW);
                return;
            }
            boolean cutTopRight = sheetMode || shape == Ui.SHAPE_OCT;
            boolean cutBottom = !sheetMode;
            p.moveTo(l + c, t);
            if (cutTopRight) {
                p.lineTo(r - c, t);
                p.lineTo(r, t + c);
            } else {
                p.lineTo(r, t);
            }
            if (cutBottom) {
                p.lineTo(r, b - c);
                p.lineTo(r - c, b);
                p.lineTo(l + c, b);
                p.lineTo(l, b - c);
            } else {
                p.lineTo(r, b);
                p.lineTo(l, b);
            }
            p.lineTo(l, t + c);
            p.close();
            return;
        }
        float rr;
        if (shape == Ui.SHAPE_PILL) {
            rr = sheetMode ? Math.min(30f * d, h * 0.5f)
                    : (h <= 48f * d ? h * 0.5f : Math.min(radiusPx * 1.5f, h * 0.5f));
        } else if (shape == Ui.SHAPE_TUBE) {
            rr = sheetMode ? Math.min(30f * d, h * 0.5f)
                    : (h <= 48f * d ? h * 0.5f : Math.min(radiusPx + 2f * d, h * 0.5f));
        } else {
            rr = radiusPx;
        }
        rr = Math.max(0f, Math.min(rr, Math.min(w, h) * 0.5f));
        if (sheetMode) {
            float[] rrArr = new float[] { rr, rr, rr, rr, 0f, 0f, 0f, 0f };
            p.addRoundRect(new RectF(l, t, r, b), rrArr, Path.Direction.CW);
        } else {
            p.addRoundRect(l, t, r, b, rr, rr, Path.Direction.CW);
        }
    }

    public static void decorate(Canvas canvas, Paint p, float l, float t, float w, float h, float radiusPx, boolean sheetMode, int cut, int ring) {
        float d = dense();
        if (h < 24f * d || w < 24f * d) return;
        int shape = Ui.SHAPE;
        if (shape == Ui.SHAPE_CHAMFER && cut != 0) {
            float c = sheetMode ? sheetCut(w, h) : cutOf(w, h, radiusPx);
            if (c > 0.5f) {
                float r = l + w;
                float b = t + h;
                float off = Math.min(c * 0.25f, 2f * d);
                p.setStyle(Paint.Style.STROKE);
                p.setStrokeCap(Paint.Cap.ROUND);
                p.setStrokeWidth(Math.max(1.2f, 1.8f * d));
                p.setColor(cut);
                canvas.drawLine(l, t + c - off, l + c - off, t, p);
                if (sheetMode) canvas.drawLine(r - c + off, t, r, t + c - off, p);
                else canvas.drawLine(r - c + off, b, r, b - c + off, p);
                p.setStrokeCap(Paint.Cap.BUTT);
            }
        } else if ((shape == Ui.SHAPE_TUBE || shape == Ui.SHAPE_OCT) && ring != 0) {
            float inset = 3f * d;
            float iw = w - inset * 2f;
            float ih = h - inset * 2f;
            if (iw > 4f * d && ih > 4f * d) {
                Path ip = new Path();
                pathFor(ip, l + inset, t + inset, iw, ih, Math.max(0f, radiusPx - d), sheetMode);
                p.setStyle(Paint.Style.STROKE);
                p.setStrokeWidth(Math.max(1f, d));
                p.setColor(ring);
                canvas.drawPath(ip, p);
            }
        }
    }

    public static void pattern(Canvas canvas, Paint p, float w, float h) {
        float d = dense();
        int shape = Ui.SHAPE;
        if (shape == Ui.SHAPE_CHAMFER) {
            float gap = 12f * d;
            p.setStyle(Paint.Style.STROKE);
            p.setStrokeWidth(Math.max(1f, d * 0.6f));
            p.setColor(Ui.alpha(Ui.ACCENT, 20));
            for (float x = gap; x < w; x += gap) canvas.drawLine(x, 0, x, h, p);
            for (float y = gap; y < h; y += gap) canvas.drawLine(0, y, w, y, p);
        } else if (shape == Ui.SHAPE_PILL) {
            float gap = 3f * d;
            p.setStyle(Paint.Style.FILL);
            p.setColor(0x38000000);
            float lh = Math.max(1f, d * 0.5f);
            for (float y = 0; y < h; y += gap) canvas.drawRect(0, y, w, y + lh, p);
        } else if (shape == Ui.SHAPE_TUBE) {
            float gap = 6f * d;
            p.setStyle(Paint.Style.STROKE);
            p.setStrokeWidth(Math.max(1f, d * 0.5f));
            p.setColor(Ui.alpha(Ui.ACCENT, 20));
            for (float y = gap; y < h; y += gap) canvas.drawLine(0, y, w, y, p);
        } else if (shape == Ui.SHAPE_OCT) {
            float gap = 9f * d;
            p.setStyle(Paint.Style.STROKE);
            p.setStrokeWidth(Math.max(1f, d * 0.5f));
            p.setColor(Ui.alpha(Ui.ACCENT, 16));
            for (float x = -h; x < w + h; x += gap) canvas.drawLine(x, 0, x + h, h, p);
        } else {
            float gap = Math.max(1f, 12f * d);
            p.setStyle(Paint.Style.FILL);
            p.setColor(0x0AFFFFFF);
            float dr = Math.max(1f, d * 0.75f);
            for (float y = gap / 2f; y < h; y += gap) {
                for (float x = gap / 2f; x < w; x += gap) {
                    canvas.drawCircle(x, y, dr, p);
                }
            }
        }
    }

    @Override
    public void draw(Canvas canvas) {
        Rect b = getBounds();
        int w = b.width();
        int h = b.height();
        if (w <= 0 || h <= 0) return;
        float inset = strokeWidth > 0f ? strokeWidth * 0.5f : 0f;
        float l = b.left + inset;
        float t = b.top + inset;
        float iw = w - inset * 2f;
        float ih = h - inset * 2f;
        if (iw <= 0f || ih <= 0f) return;
        pathFor(path, l, t, iw, ih, radius, sheetMode);

        paint.setShader(null);
        paint.setStyle(Paint.Style.FILL);
        if (hasGradient) {
            paint.setShader(new LinearGradient(l, t, l, t + ih, gradTop, gradBottom, Shader.TileMode.CLAMP));
        } else {
            paint.setColor(fillColor);
        }
        canvas.drawPath(path, paint);
        paint.setShader(null);

        if (hasTint) {
            int sc = canvas.save();
            canvas.clipPath(path);
            paint.setShader(new LinearGradient(l, t, l, t + ih, tintTop, tintBottom, Shader.TileMode.CLAMP));
            canvas.drawRect(l, t, l + iw, t + ih, paint);
            paint.setShader(null);
            canvas.restoreToCount(sc);
        }

        if (strokeWidth > 0f) {
            paint.setStyle(Paint.Style.STROKE);
            paint.setStrokeWidth(strokeWidth);
            paint.setColor(strokeColor);
            if (dashed) paint.setPathEffect(new DashPathEffect(new float[] { dash, gap }, 0f));
            canvas.drawPath(path, paint);
            if (dashed) paint.setPathEffect(null);
        }

        if (cutColor != 0 || ringColor != 0) {
            decorate(canvas, paint, l, t, iw, ih, radius, sheetMode, cutColor, ringColor);
        }
    }

    @Override
    public void setAlpha(int alpha) {
    }

    @Override
    public void setColorFilter(ColorFilter colorFilter) {
    }

    @Override
    public int getOpacity() {
        return PixelFormat.TRANSLUCENT;
    }
}
