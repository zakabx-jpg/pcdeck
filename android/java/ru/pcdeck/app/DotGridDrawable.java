package ru.pcdeck.app;

import android.content.Context;
import android.graphics.Canvas;
import android.graphics.ColorFilter;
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
    private final Paint bloom = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint haloPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint[] levelPaints = new Paint[LEVELS];

    private RadialGradient bloomA;
    private RadialGradient bloomB;

    private boolean prepared;
    private int left;
    private int top;
    private int cols;
    private int rows;
    private float[] xsDp;
    private float[] ysDp;
    private float[] xsPx;
    private float[] ysPx;
    private float[] phases;
    private byte[] levels;
    private float[] pts;
    private float[] haloPts;

    private boolean running;

    public DotGridDrawable(Context c) {
        density = c.getResources().getDisplayMetrics().density;
        fill.setColor(Ui.BG);
        haloPaint.setStyle(Paint.Style.STROKE);
        haloPaint.setStrokeCap(Paint.Cap.ROUND);
        haloPaint.setStrokeWidth(HALO_D_DP * density);
        haloPaint.setColor(0x26FCFEFF);
        float dotD = Math.max(1f, DOT_D_DP * density);
        for (int i = 0; i < LEVELS; i++) {
            float v = i / (float) (LEVELS - 1);
            float mix = v * v;
            int alpha = (int) Math.round(13 + 122 * Math.pow(v, 0.85));
            int r = (int) Math.round(255 - 115 * mix);
            int g = (int) Math.round(255 - 35 * mix);
            Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
            p.setStyle(Paint.Style.STROKE);
            p.setStrokeCap(Paint.Cap.ROUND);
            p.setStrokeWidth(dotD);
            p.setColor((Math.min(255, alpha) << 24) | (r << 16) | (g << 8) | 255);
            levelPaints[i] = p;
        }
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

    private void prepare(Rect b) {
        prepared = true;
        left = b.left;
        top = b.top;
        float wDp = b.width() / density;
        float hDp = b.height() / density;
        cols = wDp > 9f ? (int) Math.ceil((wDp - 9f) / GAP_DP) : 0;
        rows = hDp > 9f ? (int) Math.ceil((hDp - 9f) / GAP_DP) : 0;
        xsDp = new float[cols];
        ysDp = new float[rows];
        xsPx = new float[cols];
        ysPx = new float[rows];
        for (int c = 0; c < cols; c++) {
            xsDp[c] = 9f + GAP_DP * c;
            xsPx[c] = left + xsDp[c] * density;
        }
        for (int r = 0; r < rows; r++) {
            ysDp[r] = 9f + GAP_DP * r;
            ysPx[r] = top + ysDp[r] * density;
        }
        int count = cols * rows;
        phases = new float[count];
        levels = new byte[count];
        pts = new float[count * 2];
        haloPts = new float[count * 2];
        for (int r = 0; r < rows; r++) {
            for (int c = 0; c < cols; c++) phases[r * cols + c] = dotPhase(c, r);
        }
        float bw = b.width();
        float bh = b.height();
        bloomA = makeBloom(left + bw * 0.84f, top - bh * 0.06f, bw * 1.11f, 0.484f, 0x243EA0FF);
        bloomB = makeBloom(left - bw * 0.08f, top + bh * 0.02f, bw * 0.75f, 0.57f, 0x0E3EA0FF);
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

    @Override
    public void draw(Canvas canvas) {
        Rect b = getBounds();
        canvas.drawRect(b, fill);
        if (b.width() <= 0 || b.height() <= 0) return;
        if (!prepared) prepare(b);
        bloom.setShader(bloomA);
        canvas.drawRect(b, bloom);
        bloom.setShader(bloomB);
        canvas.drawRect(b, bloom);
        bloom.setShader(null);

        double t = (SystemClock.uptimeMillis() % 3600000L) / 1000.0;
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
