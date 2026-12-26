package ru.pcdeck.app;

import android.content.Context;
import android.util.AttributeSet;
import android.view.ViewGroup;

public class DeckGridView extends ViewGroup {
    private final int gapPx;
    private final int minTilePx;

    public DeckGridView(Context c) {
        this(c, null);
    }

    public DeckGridView(Context c, AttributeSet attrs) {
        super(c, attrs);
        gapPx = Ui.dp(c, 11);
        minTilePx = Ui.dp(c, 98);
    }

    private int columnsFor(int width) {
        int avail = width - getPaddingLeft() - getPaddingRight();
        if (avail <= 0) return 3;
        int cols = (avail + gapPx) / (minTilePx + gapPx);
        return Math.max(3, Math.min(6, cols));
    }

    public int getColumnCount() {
        return columnsFor(getWidth());
    }

    public int getGapPx() {
        return gapPx;
    }

    @Override
    protected LayoutParams generateDefaultLayoutParams() {
        return new LayoutParams(LayoutParams.WRAP_CONTENT, LayoutParams.WRAP_CONTENT);
    }

    @Override
    protected LayoutParams generateLayoutParams(LayoutParams p) {
        return new LayoutParams(p);
    }

    @Override
    protected boolean checkLayoutParams(LayoutParams p) {
        return p != null;
    }

    @Override
    protected void onMeasure(int widthMeasureSpec, int heightMeasureSpec) {
        int widthMode = MeasureSpec.getMode(widthMeasureSpec);
        int width = MeasureSpec.getSize(widthMeasureSpec);
        int cols = columnsFor(width);
        int avail = width - getPaddingLeft() - getPaddingRight();
        int childW = Math.max(0, (avail - gapPx * (cols - 1)) / cols);
        int childH = Math.round(childW * 1.08f);
        int childWSpec = MeasureSpec.makeMeasureSpec(childW, MeasureSpec.EXACTLY);
        int childHSpec = MeasureSpec.makeMeasureSpec(childH, MeasureSpec.EXACTLY);
        int count = getChildCount();
        for (int i = 0; i < count; i++) {
            getChildAt(i).measure(childWSpec, childHSpec);
        }
        int rows = (count + cols - 1) / cols;
        int height = getPaddingTop() + getPaddingBottom() + rows * childH + Math.max(0, rows - 1) * gapPx;
        if (widthMode == MeasureSpec.UNSPECIFIED) {
            width = getPaddingLeft() + getPaddingRight() + cols * childW + (cols - 1) * gapPx;
        }
        int heightMode = MeasureSpec.getMode(heightMeasureSpec);
        if (heightMode == MeasureSpec.EXACTLY) {
            height = MeasureSpec.getSize(heightMeasureSpec);
        }
        setMeasuredDimension(width, height);
    }

    @Override
    protected void onLayout(boolean changed, int l, int t, int r, int b) {
        int width = r - l;
        int cols = columnsFor(width);
        int count = getChildCount();
        if (count == 0) return;
        int childW = getChildAt(0).getMeasuredWidth();
        int childH = getChildAt(0).getMeasuredHeight();
        int left0 = getPaddingLeft();
        int top0 = getPaddingTop();
        for (int i = 0; i < count; i++) {
            int row = i / cols;
            int col = i % cols;
            int x = left0 + col * (childW + gapPx);
            int y = top0 + row * (childH + gapPx);
            getChildAt(i).layout(x, y, x + childW, y + childH);
        }
    }
}
