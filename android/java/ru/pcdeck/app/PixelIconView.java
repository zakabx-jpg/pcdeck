package ru.pcdeck.app;

import android.content.Context;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Typeface;
import android.util.AttributeSet;
import android.view.View;

public class PixelIconView extends View {
    private String icon = "";
    private int color = Ui.TEXT;
    private final Paint paint = new Paint();
    private final Paint textPaint = new Paint(Paint.ANTI_ALIAS_FLAG);

    public PixelIconView(Context c) {
        this(c, null);
    }

    public PixelIconView(Context c, AttributeSet attrs) {
        super(c, attrs);
        textPaint.setTypeface(Typeface.DEFAULT);
        textPaint.setTextAlign(Paint.Align.CENTER);
    }

    public void setIcon(String icon) {
        this.icon = icon == null ? "" : icon;
        invalidate();
    }

    public void setColor(int color) {
        this.color = color;
        invalidate();
    }

    public String getIcon() {
        return icon;
    }

    @Override
    protected void onDraw(Canvas canvas) {
        float availW = getWidth() - getPaddingLeft() - getPaddingRight();
        float availH = getHeight() - getPaddingTop() - getPaddingBottom();
        float size = Math.min(availW, availH);
        if (size <= 0) return;
        float left = getPaddingLeft() + (availW - size) / 2f;
        float top = getPaddingTop() + (availH - size) / 2f;
        if (PixelIcons.draw(canvas, paint, icon, left, top, size, color)) return;
        String glyph = PixelIcons.normalize(icon);
        if (glyph.isEmpty()) return;
        textPaint.setColor(color);
        textPaint.setTextSize(size * 0.82f);
        float cy = top + size / 2f - (textPaint.descent() + textPaint.ascent()) / 2f;
        canvas.drawText(glyph, left + size / 2f, cy, textPaint);
    }
}
