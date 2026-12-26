package ru.pcdeck.app;

import android.content.Context;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Path;
import android.util.AttributeSet;
import android.view.View;

public class DotMatrixView extends View {
    private static final String[][] DIGITS = {
            {"01110", "10001", "10001", "10001", "10001", "10001", "01110"},
            {"00100", "01100", "00100", "00100", "00100", "00100", "01110"},
            {"01110", "10001", "00001", "00010", "00100", "01000", "11111"},
            {"01110", "10001", "00001", "00110", "00001", "10001", "01110"},
            {"00010", "00110", "01010", "10010", "11111", "00010", "00010"},
            {"11111", "10000", "11110", "00001", "00001", "10001", "01110"},
            {"01110", "10000", "11110", "10001", "10001", "10001", "01110"},
            {"11111", "00001", "00010", "00100", "01000", "01000", "01000"},
            {"01110", "10001", "10001", "01110", "10001", "10001", "01110"},
            {"01110", "10001", "10001", "01111", "00001", "00001", "01110"}
    };

    private final Paint fill = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint dotPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint stroke = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path clip = new Path();
    private String code = "";
    private final float density;

    public DotMatrixView(Context c) {
        this(c, null);
    }

    public DotMatrixView(Context c, AttributeSet attrs) {
        super(c, attrs);
        density = c.getResources().getDisplayMetrics().density;
        stroke.setStyle(Paint.Style.STROKE);
        stroke.setStrokeWidth(Math.max(1f, density));
        stroke.setColor(0x13FFFFFF);
    }

    public void setCode(String value) {
        StringBuilder sb = new StringBuilder();
        if (value != null) {
            for (int i = 0; i < value.length() && sb.length() < 6; i++) {
                char ch = value.charAt(i);
                if (ch >= '0' && ch <= '9') sb.append(ch);
            }
        }
        String next = sb.toString();
        if (!next.equals(code)) {
            code = next;
            invalidate();
        }
    }

    @Override
    protected void onDraw(Canvas canvas) {
        float w = getWidth();
        float h = getHeight();
        if (w <= 0 || h <= 0) return;
        Context c = getContext();
        float radius = Ui.dp(c, 16);
        fill.setStyle(Paint.Style.FILL);
        fill.setColor(0xFF06090D);
        canvas.drawRoundRect(0, 0, w, h, radius, radius, fill);

        clip.reset();
        clip.addRoundRect(0, 0, w, h, radius, radius, Path.Direction.CW);
        canvas.save();
        canvas.clipPath(clip);
        float gap = Math.max(1f, Ui.dp(c, 10));
        dotPaint.setColor(0x0AFFFFFF);
        float tr = Math.max(1f, density * 0.5f);
        for (float y = gap / 2f; y < h; y += gap) {
            for (float x = gap / 2f; x < w; x += gap) {
                canvas.drawCircle(x, y, tr, dotPaint);
            }
        }
        canvas.restore();

        float inset = stroke.getStrokeWidth() / 2f;
        canvas.drawRoundRect(inset, inset, w - inset, h - inset, radius - inset, radius - inset, stroke);

        float padH = Ui.dp(c, 14);
        float slotGap = Ui.dp(c, 8);
        float slotW = (w - padH * 2f - slotGap * 5f) / 6f;
        float availH = h - Ui.dp(c, 24);
        float digitW = Math.min(slotW, availH * 5f / 7f);
        if (digitW <= 0f) return;
        float digitH = digitW * 7f / 5f;
        float totalW = 6f * digitW + 5f * slotGap;
        float x0 = (w - totalW) / 2f;
        float y0 = (h - digitH) / 2f;
        float cell = digitW / 5f;

        for (int i = 0; i < 6; i++) {
            float sx = x0 + i * (digitW + slotGap);
            String[] pat = i < code.length() ? DIGITS[code.charAt(i) - '0'] : null;
            for (int r = 0; r < 7; r++) {
                for (int col = 0; col < 5; col++) {
                    float cx = sx + (col + 0.5f) * cell;
                    float cy = y0 + (r + 0.5f) * cell;
                    boolean live = pat != null && pat[r].charAt(col) == '1';
                    if (live) {
                        dotPaint.setColor(0x266AD3FF);
                        canvas.drawCircle(cx, cy, cell * 0.62f, dotPaint);
                        dotPaint.setColor(0xFFF6FAFF);
                        canvas.drawCircle(cx, cy, cell * 0.37f, dotPaint);
                    } else if (pat != null) {
                        dotPaint.setColor(0x1CFFFFFF);
                        canvas.drawCircle(cx, cy, cell * 0.12f, dotPaint);
                    } else {
                        dotPaint.setColor(0x24FFFFFF);
                        canvas.drawCircle(cx, cy, cell * 0.17f, dotPaint);
                    }
                }
            }
        }
    }
}
