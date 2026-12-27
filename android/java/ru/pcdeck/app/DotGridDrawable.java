package ru.pcdeck.app;

import android.content.Context;
import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.ColorFilter;
import android.graphics.LinearGradient;
import android.graphics.Matrix;
import android.graphics.Paint;
import android.graphics.PixelFormat;
import android.graphics.RadialGradient;
import android.graphics.Rect;
import android.graphics.Shader;
import android.graphics.drawable.Drawable;
import android.os.SystemClock;

public class DotGridDrawable extends Drawable implements Runnable {
    private static final int LEVELS = 40;
    private static final int FRAME_MS = 40;
    private static final float GAP_DP = 18f;
    private static final float DOT_D_DP = 1.1f;
    private static final float HALO_D_DP = 3f;
    private static final float TWO_PI_1024 = (float) (Math.PI * 2.0 / 1024.0);

    private final float density;
    private final Paint fill = new Paint();
    private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint haloPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint[] levelPaints = new Paint[LEVELS];

    private Bitmap staticLayer;
    private String cacheKey;

    private boolean prepared;
    private int left;
    private int top;
    private int width;
    private int height;
    private String mode = "dots";
    private int cols;
    private int rows;
    private float hy;
    private float[] xsDp;
    private float[] ysDp;
    private float[] xsPx;
    private float[] ysPx;
    private float[] phases;
    private byte[] levels;
    private float[] pts;
    private float[] haloPts;
    private LinearGradient scanTrail;
    private LinearGradient crtBand;
    private float crtBandH;
    private final Matrix shaderMatrix = new Matrix();

    private boolean running;

    public DotGridDrawable(Context c) {
        density = c.getResources().getDisplayMetrics().density;
        haloPaint.setStyle(Paint.Style.STROKE);
        haloPaint.setStrokeCap(Paint.Cap.ROUND);
        haloPaint.setStrokeWidth(HALO_D_DP * density);
    }

    public void setRunning(boolean run) {
        if (running == run) return;
        running = run;
        unscheduleSelf(this);
        if (run) scheduleSelf(this, SystemClock.uptimeMillis() + FRAME_MS);
    }

    @Override
    public void run() {
        if (!running) return;
        invalidateSelf();
        scheduleSelf(this, SystemClock.uptimeMillis() + FRAME_MS);
    }

    @Override
    protected void onBoundsChange(Rect bounds) {
        prepared = false;
    }

    private void buildLevelPaints() {
        int aR = Color.red(Ui.ACCENT);
        int aG = Color.green(Ui.ACCENT);
        int aB = Color.blue(Ui.ACCENT);
        int baseR = Math.min(255, aR + Math.round((255 - aR) * 0.3f));
        int baseG = Math.min(255, aG + Math.round((255 - aG) * 0.3f));
        int baseB = Math.min(255, aB + Math.round((255 - aB) * 0.3f));
        float dotD = Math.max(1f, DOT_D_DP * density);
        for (int i = 0; i < LEVELS; i++) {
            float v = i / (float) (LEVELS - 1);
            float mix = v * v;
            int alpha = (int) Math.round(13 + 122 * Math.pow(v, 0.85));
            int r = (int) Math.round(255 - (255 - baseR) * mix);
            int g = (int) Math.round(255 - (255 - baseG) * mix);
            int b = (int) Math.round(255 - (255 - baseB) * mix);
            Paint p = levelPaints[i];
            if (p == null) {
                p = new Paint(Paint.ANTI_ALIAS_FLAG);
                levelPaints[i] = p;
            }
            p.setStyle(Paint.Style.STROKE);
            p.setStrokeCap(Paint.Cap.ROUND);
            p.setStrokeWidth(dotD);
            p.setColor((Math.min(255, alpha) << 24) | (r << 16) | (g << 8) | b);
        }
    }

    private void prepare(Rect b) {
        prepared = true;
        mode = Ui.BACKDROP == null ? "dots" : Ui.BACKDROP;
        left = b.left;
        top = b.top;
        width = b.width();
        height = b.height();
        float w = width;
        float h = height;
        float wDp = w / density;
        float hDp = h / density;
        cols = wDp > 9f ? (int) Math.ceil((wDp - 9f) / GAP_DP) : 0;
        rows = hDp > 9f ? (int) Math.ceil((hDp - 9f) / GAP_DP) : 0;
        xsDp = new float[cols];
        ysDp = new float[rows];
        xsPx = new float[cols];
        ysPx = new float[rows];
        for (int c = 0; c < cols; c++) {
            xsDp[c] = 9f + GAP_DP * c;
            xsPx[c] = xsDp[c] * density;
        }
        for (int r = 0; r < rows; r++) {
            ysDp[r] = 9f + GAP_DP * r;
            ysPx[r] = ysDp[r] * density;
        }
        int count = cols * rows;
        phases = new float[count];
        levels = new byte[count];
        pts = new float[count * 2];
        haloPts = new float[count * 2];
        for (int r = 0; r < rows; r++) {
            for (int c = 0; c < cols; c++) phases[r * cols + c] = dotPhase(c, r);
        }
        buildLevelPaints();
        haloPaint.setColor(Ui.alpha(Ui.BRIGHT, 0x26));
        hy = h * 0.40f;
        scanTrail = new LinearGradient(0f, 0f, 0f, 96f * density, Ui.alpha(Ui.ACCENT, 0), Ui.alpha(Ui.ACCENT, 30), Shader.TileMode.CLAMP);
        crtBandH = 140f * density;
        crtBand = new LinearGradient(0f, 0f, 0f, crtBandH,
                new int[] { Ui.alpha(Ui.ACCENT, 0), Ui.alpha(Ui.ACCENT, 22), Ui.alpha(Ui.ACCENT, 0) },
                new float[] { 0f, 0.5f, 1f }, Shader.TileMode.CLAMP);
        ensureStatic();
    }

    private void ensureStatic() {
        String key = Ui.themeId() + "|" + mode + "|" + width + "x" + height;
        if (staticLayer != null && key.equals(cacheKey)) return;
        cacheKey = key;
        if (staticLayer != null) {
            try { staticLayer.recycle(); } catch (Exception ignored) { }
            staticLayer = null;
        }
        if (width <= 0 || height <= 0) return;
        Bitmap bmp = Bitmap.createBitmap(width, height, Bitmap.Config.ARGB_8888);
        Canvas c = new Canvas(bmp);
        c.drawColor(Ui.BG);
        float w = width;
        float h = height;
        float d = density;
        if ("scan".equals(mode)) {
            Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
            p.setStyle(Paint.Style.STROKE);
            p.setStrokeWidth(Math.max(1f, d * 0.5f));
            p.setColor(Color.argb(9, 255, 255, 255));
            float step = 24f * d;
            for (float x = 0; x < w; x += step) c.drawLine(x, 0, x, h, p);
            for (float y = 0; y < h; y += step) c.drawLine(0, y, w, y, p);
            p.setColor(Ui.alpha(Ui.ACCENT, 58));
            float mark = 96f * d;
            for (float y = mark; y < h; y += mark) {
                for (float x = mark; x < w; x += mark) {
                    c.drawLine(x - 5f * d, y, x + 5f * d, y, p);
                    c.drawLine(x, y - 5f * d, x, y + 5f * d, p);
                }
            }
        } else if ("crt".equals(mode)) {
            drawGlow(c, w * 0.5f - 330f * d, h * 0.5f - 260f * d, 660f * d, 520f * d, Ui.alpha(Ui.GLOW, 26));
            Paint p = new Paint();
            p.setStyle(Paint.Style.FILL);
            p.setColor(Color.argb(70, 0, 0, 0));
            float lh = Math.max(1f, d * 0.5f);
            for (float y = 0; y < h; y += 3f * d) c.drawRect(0, y, w, y + lh, p);
            float ev = Math.min(140f * d, Math.max(40f * d, h / 5f));
            float eh = Math.min(120f * d, Math.max(36f * d, w / 4f));
            p.setShader(new LinearGradient(0, 0, 0, ev, Color.argb(110, 0, 0, 0), Color.argb(0, 0, 0, 0), Shader.TileMode.CLAMP));
            c.drawRect(0, 0, w, ev, p);
            p.setShader(new LinearGradient(0, h - ev, 0, h, Color.argb(0, 0, 0, 0), Color.argb(110, 0, 0, 0), Shader.TileMode.CLAMP));
            c.drawRect(0, h - ev, w, h, p);
            p.setShader(new LinearGradient(0, 0, eh, 0, Color.argb(90, 0, 0, 0), Color.argb(0, 0, 0, 0), Shader.TileMode.CLAMP));
            c.drawRect(0, 0, eh, h, p);
            p.setShader(new LinearGradient(w - eh, 0, w, 0, Color.argb(0, 0, 0, 0), Color.argb(90, 0, 0, 0), Shader.TileMode.CLAMP));
            c.drawRect(w - eh, 0, w, h, p);
            p.setShader(null);
        } else if ("grid".equals(mode)) {
            float depth = h - hy;
            drawGlow(c, w * 0.5f - w * 0.65f, hy - h * 0.20f, w * 1.3f, h * 0.42f, Ui.alpha(Ui.GLOW, 60));
            Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
            if (depth > 1f) {
                p.setShader(new LinearGradient(0, hy, 0, h, Ui.alpha(Ui.ACCENT, 18), Ui.alpha(Ui.ACCENT, 0), Shader.TileMode.CLAMP));
                c.drawRect(0, hy, w, h, p);
                p.setShader(null);
            }
            p.setStyle(Paint.Style.FILL);
            for (int i = 0; i < 90; i++) {
                float sx = hash(i * 7 + 1) * w;
                float sy = hash(i * 7 + 2) * hy * 0.94f;
                float sr = (0.5f + hash(i * 7 + 3) * 0.9f) * d;
                int sa = 28 + (int) (hash(i * 7 + 4) * 56f);
                p.setColor(Color.argb(sa, 255, 255, 255));
                c.drawCircle(sx, sy, sr, p);
            }
            p.setStyle(Paint.Style.STROKE);
            p.setStrokeWidth(Math.max(1f, 1.6f * d));
            p.setColor(Ui.alpha(Ui.ACCENT, 150));
            c.drawLine(0, hy, w, hy, p);
        } else if ("embers".equals(mode)) {
            drawGlow(c, w * 0.5f - 300f * d, h - 170f * d, 600f * d, 340f * d, Ui.alpha(Ui.GLOW, 46));
            drawGlow(c, w * 0.72f - 220f * d, -190f * d, 440f * d, 360f * d, Ui.alpha(Ui.GLOW, 22));
        } else {
            Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
            p.setShader(makeBloom(w * 0.84f, -h * 0.06f, w * 1.11f, 0.484f, Ui.alpha(Ui.GLOW, 0x24)));
            c.drawRect(0, 0, w, h, p);
            p.setShader(makeBloom(-w * 0.08f, h * 0.02f, w * 0.75f, 0.57f, Ui.alpha(Ui.GLOW, 0x0E)));
            c.drawRect(0, 0, w, h, p);
            p.setShader(null);
        }
        staticLayer = bmp;
    }

    private void drawGlow(Canvas c, float x, float y, float w, float h, int center) {
        if (w <= 0f || h <= 0f) return;
        float cx = x + w * 0.56f;
        float cy = y + h * 0.34f;
        float rx = Math.max(cx - x, x + w - cx);
        float ry = Math.max(cy - y, y + h - cy);
        RadialGradient g = new RadialGradient(0f, 0f, 1f, center, center & 0x00FFFFFF, Shader.TileMode.CLAMP);
        Matrix m = new Matrix();
        m.setTranslate(cx, cy);
        m.preScale(rx, ry);
        g.setLocalMatrix(m);
        Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        p.setStyle(Paint.Style.FILL);
        p.setShader(g);
        c.drawRect(x, y, x + w, y + h, p);
    }

    private static RadialGradient makeBloom(float cx, float cy, float radius, float squash, int color) {
        if (radius <= 0f) radius = 1f;
        RadialGradient g = new RadialGradient(cx, cy, radius, color, color & 0x00FFFFFF, Shader.TileMode.CLAMP);
        Matrix m = new Matrix();
        m.setScale(1f, squash, cx, cy);
        g.setLocalMatrix(m);
        return g;
    }

    private static float dotPhase(int gx, int gy) {
        int h = gx * 374761393 + gy * 668265263;
        h = (h ^ (h >>> 13)) * 1274126177;
        h ^= h >>> 16;
        return (h & 1023) * TWO_PI_1024;
    }

    private static float hash(int n) {
        int h = n * 374761393;
        h = (h ^ (h >>> 13)) * 1274126177;
        h ^= h >>> 16;
        return (h & 0xFFFF) / 65535f;
    }

    private static int mixColor(int a, int b, float k) {
        if (k <= 0f) return a;
        if (k >= 1f) return b;
        int aa = Math.round(Color.alpha(a) + (Color.alpha(b) - Color.alpha(a)) * k);
        int rr = Math.round(Color.red(a) + (Color.red(b) - Color.red(a)) * k);
        int gg = Math.round(Color.green(a) + (Color.green(b) - Color.green(a)) * k);
        int bb = Math.round(Color.blue(a) + (Color.blue(b) - Color.blue(a)) * k);
        return Color.argb(aa, rr, gg, bb);
    }

    @Override
    public void draw(Canvas canvas) {
        Rect b = getBounds();
        if (b.width() <= 0 || b.height() <= 0) return;
        if (!prepared || b.left != left || b.top != top || b.width() != width || b.height() != height) prepare(b);
        fill.setColor(Ui.BG);
        canvas.drawRect(b, fill);
        if (staticLayer != null) canvas.drawBitmap(staticLayer, left, top, null);
        int save = canvas.save();
        canvas.translate(left, top);
        float t = (SystemClock.uptimeMillis() % 3600000L) / 1000f;
        String m = mode;
        if ("scan".equals(m)) drawScan(canvas, t);
        else if ("crt".equals(m)) drawCrt(canvas, t);
        else if ("grid".equals(m)) drawGrid(canvas, t);
        else if ("embers".equals(m)) drawEmbers(canvas, t);
        else drawDots(canvas, t);
        canvas.restoreToCount(save);
    }

    private void drawDots(Canvas canvas, float t) {
        double p1 = t * 1.15;
        double p2 = t * 0.85;
        double p3 = t * 2.1;
        double p4 = t * 0.5;
        int hi = 0;
        int idx = 0;
        for (int r = 0; r < rows; r++) {
            float y = ysDp[r];
            for (int c = 0; c < cols; c++, idx++) {
                float x = xsDp[c];
                double wa = Math.sin((x + y * 0.62) * 0.054 - p1);
                double wb = Math.sin((x * 0.78 - y) * 0.047 + p2);
                double ca = 0, cb = 0;
                if (wa > 0) {
                    double a2 = wa * wa;
                    ca = a2 * a2 * wa;
                }
                if (wb > 0) {
                    double b2 = wb * wb;
                    cb = b2 * b2 * wb;
                }
                double tw = Math.sin(p3 + phases[idx]);
                double sp = 0;
                if (tw > 0) {
                    double s2 = tw * tw;
                    double s4 = s2 * s2;
                    double s8 = s4 * s4;
                    sp = s8 * s8;
                }
                double breath = 0.5 + 0.5 * Math.sin(y * 0.05 + x * 0.012 + p4);
                double v = 0.80 * ca + 0.55 * cb + 0.66 * sp + 0.07 * breath;
                if (v > 1.0) v = 1.0;
                int li = (int) (v * (LEVELS - 1) + 0.5);
                levels[idx] = (byte) li;
                if (li > 22) {
                    haloPts[hi++] = xsPx[c];
                    haloPts[hi++] = ysPx[r];
                }
            }
        }
        if (hi > 0) canvas.drawPoints(haloPts, 0, hi, haloPaint);
        for (int l = 0; l < LEVELS; l++) {
            int n = 0;
            for (int r = 0; r < rows; r++) {
                float yy = ysPx[r];
                int row = r * cols;
                for (int c = 0; c < cols; c++) {
                    if ((levels[row + c] & 0xFF) == l) {
                        pts[n++] = xsPx[c];
                        pts[n++] = yy;
                    }
                }
            }
            if (n > 0) canvas.drawPoints(pts, 0, n, levelPaints[l]);
        }
    }

    private void drawScan(Canvas canvas, float t) {
        float w = width;
        float h = height;
        float d = density;
        float period = 3.4f;
        float phase = (t / period) % 1f;
        float yb = phase * (h + 180f * d) - 90f * d;
        float trailH = 96f * d;
        float trailY = yb - trailH;
        if (trailY + trailH > 0 && trailY < h) {
            shaderMatrix.setTranslate(0f, trailY);
            scanTrail.setLocalMatrix(shaderMatrix);
            paint.setStyle(Paint.Style.FILL);
            paint.setShader(scanTrail);
            canvas.drawRect(0, trailY, w, trailY + trailH, paint);
            paint.setShader(null);
        }
        paint.setStyle(Paint.Style.FILL);
        paint.setColor(Ui.alpha(Ui.ACCENT, 150));
        canvas.drawRect(0, yb, w, yb + 3f * d, paint);
        paint.setColor(Ui.alpha(Ui.ACCENT, 60));
        float thin = Math.max(1f, d * 0.5f);
        canvas.drawRect(0, yb - 14f * d, w, yb - 14f * d + thin, paint);
        float step = 24f * d;
        int nCols = (int) (w / step);
        int nRows = (int) (h / step) + 1;
        for (int gy = 0; gy < nRows; gy++) {
            for (int gx = 0; gx < nCols; gx++) {
                float r = hash(gx * 131 + gy * 977 + 17);
                if (r >= 0.045f) continue;
                float blink = (float) Math.sin(t * (1.4f + r * 40f) + r * 91f);
                if (blink <= 0.35f) continue;
                int ba = (int) (40f + 110f * blink);
                if (ba > 255) ba = 255;
                paint.setColor(Ui.alpha(Ui.ACCENT, ba));
                float bx = gx * step + 9f * d;
                float by = gy * step + 9f * d;
                canvas.drawRect(bx, by, bx + 6f * d, by + 6f * d, paint);
            }
        }
    }

    private void drawCrt(Canvas canvas, float t) {
        float w = width;
        float h = height;
        float d = density;
        float period = 6.8f;
        float phase = (t / period) % 1f;
        float yd = phase * (h + 260f * d) - 130f * d;
        float bandY = yd - crtBandH / 2f;
        if (bandY + crtBandH > 0 && bandY < h) {
            shaderMatrix.setTranslate(0f, bandY);
            crtBand.setLocalMatrix(shaderMatrix);
            paint.setStyle(Paint.Style.FILL);
            paint.setShader(crtBand);
            canvas.drawRect(0, bandY, w, bandY + crtBandH, paint);
            paint.setShader(null);
        }
        paint.setStyle(Paint.Style.STROKE);
        paint.setStrokeWidth(Math.max(1f, d * 0.5f));
        paint.setColor(Ui.alpha(Ui.ACCENT, 45));
        canvas.drawLine(0, yd, w, yd, paint);
        float fl = (float) (Math.sin(t * 29f) * Math.sin(t * 11.3f));
        if (fl > 0.86f) {
            paint.setStyle(Paint.Style.FILL);
            paint.setColor(Ui.alpha(Ui.BRIGHT, 10));
            canvas.drawRect(0, 0, w, h, paint);
        }
    }

    private void drawGrid(Canvas canvas, float t) {
        float w = width;
        float h = height;
        float d = density;
        float depth = h - hy;
        float cx = w * 0.5f;
        paint.setStyle(Paint.Style.FILL);
        for (int i = 0; i < 16; i++) {
            float sx = hash(i * 11 + 3) * w;
            float sy = hash(i * 11 + 7) * hy * 0.9f;
            float ph = hash(i * 11 + 5) * 6.2831853f;
            float tw = 0.5f + 0.5f * (float) Math.sin(t * (1.2f + hash(i * 11 + 9) * 2.2f) + ph);
            tw *= tw;
            int sa = (int) (170f * tw);
            if (sa < 8) continue;
            paint.setColor(Color.argb(sa, 255, 255, 255));
            float r = (0.8f + hash(i * 11 + 1) * 1.0f) * d;
            canvas.drawCircle(sx, sy, r, paint);
        }
        paint.setStyle(Paint.Style.STROKE);
        paint.setStrokeWidth(Math.max(1f, d * 0.5f));
        for (int i = 0; i < 16; i++) {
            float dd = ((i / 16f) + t * 0.16f) % 1f;
            float y = hy + depth * (float) Math.pow(dd, 2.15);
            int la = (int) Math.round(22f + 120f * dd);
            if (la > 255) la = 255;
            paint.setColor(Ui.alpha(Ui.ACCENT, la));
            canvas.drawLine(0, y, w, y, paint);
        }
        paint.setColor(Ui.alpha(Ui.ACCENT, 74));
        for (int k = -14; k <= 14; k++) {
            float xb = cx + k * 54f * d;
            float xt = cx + (xb - cx) * 0.08f;
            canvas.drawLine(xt, hy, xb, h, paint);
        }
    }

    private void drawEmbers(Canvas canvas, float t) {
        float w = width;
        float h = height;
        float d = density;
        paint.setStyle(Paint.Style.FILL);
        for (int i = 0; i < 56; i++) {
            float h1 = hash(i * 5 + 1);
            float h2 = hash(i * 5 + 2);
            float h3 = hash(i * 5 + 3);
            float h4 = hash(i * 5 + 4);
            float speed = 0.055f + 0.09f * h3;
            float rise = (t * speed + h1) % 1f;
            float y = h + 12f * d - rise * (h + 36f * d);
            float x = h1 * w + (float) Math.sin(t * (0.5f + h2 * 0.9f) + h4 * 6.2831853f) * (8f + 26f * h2) * d
                    + rise * (h3 - 0.5f) * 60f * d;
            float size = (1.1f + 2.4f * h2 * (0.35f + 0.65f * rise)) * d;
            float fade = (float) Math.sin(Math.PI * rise);
            if (fade < 0f) fade = 0f;
            int alpha = (int) Math.round(200f * fade * (0.35f + 0.65f * h4));
            if (alpha < 4) continue;
            if (alpha > 255) alpha = 255;
            float hs = size * 2.6f;
            paint.setColor(Ui.alpha(Ui.ACCENT, alpha / 5));
            canvas.drawCircle(x, y, hs * 0.5f, paint);
            paint.setColor(Ui.alpha(mixColor(Ui.ACCENT, Ui.BRIGHT, h4 * 0.7f), alpha));
            canvas.drawCircle(x, y, size * 0.5f, paint);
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
