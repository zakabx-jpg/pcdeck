package ru.pcdeck.app;

import android.content.Context;
import android.util.AttributeSet;
import android.view.View;
import android.view.ViewGroup;

public class DeckGridView extends ViewGroup {
    private static final int MIN_COLS = 3;
    private static final int MIN_RESULT_COLS = 2;
    private static final int MAX_PORTRAIT_COLS = 6;
    private static final int MAX_PORTRAIT_RESULT_COLS = 7;
    private static final int MAX_LANDSCAPE_COLS = 12;
    private static final float TILE_ASPECT = 1.08f;

    private final int portraitGapPx;
    private final int portraitMinTilePx;
    private final int landscapeGapPx;
    private final int landscapeMinTilePx;
    private final int landscapeMaxTilePx;

    private boolean landscape;
    private int viewportHeightPx;
    private int tileSize = ButtonStore.TILE_SIZE_DEFAULT;

    private static class Metrics {
        int cols;
        int gap;
        int childW;
        int childH;
        int rows;
    }

    public DeckGridView(Context c) {
        this(c, null);
    }

    public DeckGridView(Context c, AttributeSet attrs) {
        super(c, attrs);
        portraitGapPx = Ui.dp(c, 11);
        portraitMinTilePx = Ui.dp(c, 98);
        landscapeGapPx = Ui.dp(c, 10);
        landscapeMinTilePx = Ui.dp(c, 76);
        landscapeMaxTilePx = Ui.dp(c, 136);
    }

    public void setLandscape(boolean value) {
        if (landscape == value) return;
        landscape = value;
        requestLayout();
    }

    public void setViewportHeight(int px) {
        if (px == viewportHeightPx) return;
        viewportHeightPx = px;
        if (landscape) requestLayout();
    }

    public void setTileSize(int size) {
        int s = ButtonStore.normalizeTileSize(size);
        if (tileSize == s) return;
        tileSize = s;
        requestLayout();
    }

    private int tileColumnDelta() {
        if (tileSize == ButtonStore.TILE_SIZE_SMALL) return 1;
        if (tileSize == ButtonStore.TILE_SIZE_LARGE) return -1;
        return 0;
    }

    private int gapPx() {
        return landscape ? landscapeGapPx : portraitGapPx;
    }

    private int columnsFor(int width) {
        int avail = width - getPaddingLeft() - getPaddingRight();
        if (avail <= 0) return MIN_COLS;
        int gap = portraitGapPx;
        int cols = (avail + gap) / (portraitMinTilePx + gap);
        return Math.max(MIN_COLS, Math.min(MAX_PORTRAIT_COLS, cols));
    }

    public int getColumnCount() {
        return computeMetrics(getWidth()).cols;
    }

    public int getGapPx() {
        return gapPx();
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

    private int packRows(int cols, int count) {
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
            rows = Math.max(rows, row + 1);
            col += span;
            if (col >= cols) {
                col = 0;
                row++;
            }
        }
        return rows;
    }

    private Metrics computeMetrics(int width) {
        Metrics m = new Metrics();
        int gap = gapPx();
        int avail = width - getPaddingLeft() - getPaddingRight();
        if (avail <= 0) {
            m.cols = MIN_COLS;
            m.gap = gap;
            return m;
        }
        int count = getChildCount();
        int cols;
        if (landscape) {
            int maxCols = (avail + gap) / (landscapeMinTilePx + gap);
            maxCols = Math.max(MIN_COLS, Math.min(MAX_LANDSCAPE_COLS, maxCols));
            int minCols = (avail + gap + landscapeMaxTilePx + gap - 1) / (landscapeMaxTilePx + gap);
            minCols = Math.max(MIN_COLS, Math.min(maxCols, minCols));
            cols = maxCols;
            if (viewportHeightPx > 0 && count > 0) {
                for (int c = minCols; c <= maxCols; c++) {
                    int w = (avail - gap * (c - 1)) / c;
                    int h = Math.round(w * TILE_ASPECT);
                    int rows = packRows(c, count);
                    int total = getPaddingTop() + getPaddingBottom() + rows * h + Math.max(0, rows - 1) * gap;
                    if (total <= viewportHeightPx) {
                        cols = c;
                        break;
                    }
                }
            }
        } else {
            cols = columnsFor(width);
        }
        int limit = landscape ? MAX_LANDSCAPE_COLS : MAX_PORTRAIT_RESULT_COLS;
        cols = Math.max(MIN_RESULT_COLS, Math.min(limit, cols + tileColumnDelta()));
        m.cols = cols;
        m.gap = gap;
        m.childW = Math.max(0, (avail - gap * (cols - 1)) / cols);
        m.childH = Math.round(m.childW * TILE_ASPECT);
        m.rows = packRows(cols, count);
        return m;
    }

    @Override
    protected void onMeasure(int widthMeasureSpec, int heightMeasureSpec) {
        int widthMode = MeasureSpec.getMode(widthMeasureSpec);
        int width = MeasureSpec.getSize(widthMeasureSpec);
        Metrics m = computeMetrics(width);
        int childWSpec = MeasureSpec.makeMeasureSpec(m.childW, MeasureSpec.EXACTLY);
        int wideWSpec = MeasureSpec.makeMeasureSpec(m.childW * 2 + m.gap, MeasureSpec.EXACTLY);
        int childHSpec = MeasureSpec.makeMeasureSpec(m.childH, MeasureSpec.EXACTLY);
        int count = getChildCount();
        int compactLevel = 0;
        if (m.childW > 0) {
            if (m.childW < Ui.dp(getContext(), 84)) compactLevel = 2;
            else if (m.childW < Ui.dp(getContext(), 98)) compactLevel = 1;
        }
        for (int i = 0; i < count; i++) {
            View child = getChildAt(i);
            if (child instanceof TileView) ((TileView) child).setCompact(compactLevel, m.childW);
        }
        int col = 0;
        int row = 0;
        for (int i = 0; i < count; i++) {
            View child = getChildAt(i);
            int span = spansTwoColumns(child) ? 2 : 1;
            if (col + span > m.cols) {
                row++;
                col = 0;
            }
            child.measure(span == 2 ? wideWSpec : childWSpec, childHSpec);
            col += span;
            if (col >= m.cols) {
                col = 0;
                row++;
            }
        }
        int height = getPaddingTop() + getPaddingBottom() + m.rows * m.childH + Math.max(0, m.rows - 1) * m.gap;
        if (widthMode == MeasureSpec.UNSPECIFIED) {
            width = getPaddingLeft() + getPaddingRight() + m.cols * m.childW + (m.cols - 1) * m.gap;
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
        Metrics m = computeMetrics(width);
        int count = getChildCount();
        if (count == 0) return;
        int left0 = getPaddingLeft();
        int top0 = getPaddingTop();
        int col = 0;
        int row = 0;
        for (int i = 0; i < count; i++) {
            View child = getChildAt(i);
            int span = spansTwoColumns(child) ? 2 : 1;
            if (col + span > m.cols) {
                row++;
                col = 0;
            }
            int x = left0 + col * (m.childW + m.gap);
            int y = top0 + row * (m.childH + m.gap);
            int cw = span == 2 ? m.childW * 2 + m.gap : m.childW;
            child.layout(x, y, x + cw, y + m.childH);
            col += span;
            if (col >= m.cols) {
                col = 0;
                row++;
            }
        }
    }
}
