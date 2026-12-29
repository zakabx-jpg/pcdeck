package ru.pcdeck.app;

import android.content.Context;
import android.util.AttributeSet;
import android.view.View;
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

    private boolean spansTwoColumns(View child) {
        return child instanceof TileView && ((TileView) child).isWideTile();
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
        int wideWSpec = MeasureSpec.makeMeasureSpec(childW * 2 + gapPx, MeasureSpec.EXACTLY);
        int childHSpec = MeasureSpec.makeMeasureSpec(childH, MeasureSpec.EXACTLY);
        int count = getChildCount();
        int col = 0;
        int row = 0;
        int rows = 0;
        for (int i = 0; i < count; i++) {
            View child = getChildAt(i);
            int span = spansTwoColumns(child) ? 2 : 1;
            if (col + span > cols) {
                row++;
                col = 0;
            }
            child.measure(span == 2 ? wideWSpec : childWSpec, childHSpec);
            rows = Math.max(rows, row + 1);
            col += span;
            if (col >= cols) {
                col = 0;
                row++;
            }
        }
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
        int avail = width - getPaddingLeft() - getPaddingRight();
        int childW = Math.max(0, (avail - gapPx * (cols - 1)) / cols);
        int childH = Math.round(childW * 1.08f);
        int left0 = getPaddingLeft();
        int top0 = getPaddingTop();
        int col = 0;
        int row = 0;
        for (int i = 0; i < count; i++) {
            View child = getChildAt(i);
            int span = spansTwoColumns(child) ? 2 : 1;
            if (col + span > cols) {
                row++;
                col = 0;
            }
            int x = left0 + col * (childW + gapPx);
            int y = top0 + row * (childH + gapPx);
            int cw = span == 2 ? childW * 2 + gapPx : childW;
            child.layout(x, y, x + cw, y + childH);
            col += span;
            if (col >= cols) {
                col = 0;
                row++;
            }
        }
    }
}
