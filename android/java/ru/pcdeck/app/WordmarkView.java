package ru.pcdeck.app;

import android.content.Context;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.os.SystemClock;
import android.util.AttributeSet;
import android.view.View;

public class WordmarkView extends View {
    private final Paint paint = new Paint();
    private final int cell;
    private boolean attached;

    public WordmarkView(Context c) {
        this(c, null);
    }

    public WordmarkView(Context c, AttributeSet attrs) {
        super(c, attrs);
        cell = Math.max(1, Math.round(Ui.dp(c, 3)));
    }

    @Override
    protected void onMeasure(int widthMeasureSpec, int heightMeasureSpec) {
        setMeasuredDimension(43 * cell, 7 * cell);
    }

    @Override
    protected void onAttachedToWindow() {
        super.onAttachedToWindow();
        attached = true;
        postInvalidateDelayed(50);
    }

    @Override
    protected void onDetachedFromWindow() {
        attached = false;
        super.onDetachedFromWindow();
    }

    @Override
    protected void onDraw(Canvas canvas) {
        PixelIcons.drawWordmark(canvas, paint, 0, 0, cell, Ui.TEXT);
        long t = SystemClock.uptimeMillis() % 1150L;
        paint.setStyle(Paint.Style.FILL);
        paint.setAntiAlias(false);
        paint.setColor(t < 633L ? Ui.ACCENT : Ui.alpha(Ui.ACCENT, 0x1F));
        canvas.drawRect(41 * cell, 0, 43 * cell, 7 * cell, paint);
        if (attached) postInvalidateDelayed(50);
    }
}
