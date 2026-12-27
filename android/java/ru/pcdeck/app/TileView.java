package ru.pcdeck.app;

import android.content.Context;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.LinearGradient;
import android.graphics.Matrix;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.RadialGradient;
import android.graphics.Shader;
import android.graphics.Typeface;
import android.graphics.drawable.Drawable;
import android.text.TextUtils;
import android.view.Gravity;
import android.view.animation.OvershootInterpolator;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.TextView;

public class TileView extends FrameLayout {
    private final boolean addMode;
    private final float density;
    private final float radius;
    private boolean ready = false;
    private boolean editBadge = false;
    private boolean editing = false;
    private int tileColor = 0xFF3B82F6;
    private PixelIconView iconView;
    private TextView labelView;
    private FrameLayout badgeView;

    private final Paint bgPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint tintPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint dotPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint borderPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint miniPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path clipPath = new Path();
    private final Path borderPath = new Path();

    public TileView(Context c, boolean addMode, String icon, String label, int color) {
        super(c);
        this.addMode = addMode;
        density = c.getResources().getDisplayMetrics().density;
        radius = Ui.dp(c, 20);
        setClickable(true);
        setFocusable(true);
        setWillNotDraw(false);
        if (addMode) {
            setBackground(Ui.tileAddBg(c));
            LinearLayout box = new LinearLayout(c);
            box.setOrientation(LinearLayout.VERTICAL);
            box.setGravity(Gravity.CENTER);
            PixelIconView plus = new PixelIconView(c);
            plus.setIcon("+");
            plus.setColor(Ui.TEXT_SECONDARY);
            int ps = Ui.dp(c, 22);
            box.addView(plus, new LinearLayout.LayoutParams(ps, ps));
            TextView t = new TextView(c);
            t.setText("ДОБАВИТЬ");
            t.setTextSize(9);
            t.setTypeface(Ui.typefaceBold());
            t.setLetterSpacing(0.16f);
            t.setIncludeFontPadding(false);
            t.setTextColor(Ui.TEXT_SECONDARY);
            t.setPadding(0, Ui.dp(c, 9), 0, 0);
            box.addView(t);
            LayoutParams lp = new LayoutParams(LayoutParams.WRAP_CONTENT, LayoutParams.WRAP_CONTENT, Gravity.CENTER);
            addView(box, lp);
            ready = true;
            return;
        }
        tileColor = color;
        Drawable ripple = getResources().getDrawable(R.drawable.tile_ripple, c.getTheme());
        setForeground(ripple);
        int pad = Ui.dp(c, 12);
        setPadding(pad, pad, pad, Ui.dp(c, 11));

        iconView = new PixelIconView(c);
        iconView.setColor(Ui.TEXT);
        int is = Ui.dp(c, 27);
        LayoutParams ilp = new LayoutParams(is, is, Gravity.TOP | Gravity.START);
        addView(iconView, ilp);

        badgeView = new FrameLayout(c);
        badgeView.setBackground(Ui.roundedStroke(Ui.alpha(Ui.BG, 0xB8), Ui.dp(c, 7), Math.max(1, Ui.dp(c, 1)), Ui.alpha(Ui.ACCENT, 0x80)));
        PixelIconView pencil = new PixelIconView(c);
        pencil.setIcon("✎");
        pencil.setColor(Ui.ACCENT);
        int bp = Ui.dp(c, 5);
        pencil.setPadding(bp, bp, bp, bp);
        badgeView.addView(pencil, new FrameLayout.LayoutParams(LayoutParams.MATCH_PARENT, LayoutParams.MATCH_PARENT));
        int bs = Ui.dp(c, 22);
        LayoutParams blp = new LayoutParams(bs, bs, Gravity.TOP | Gravity.END);
        blp.topMargin = -Ui.dp(c, 3);
        blp.rightMargin = -Ui.dp(c, 3);
        badgeView.setVisibility(GONE);
        addView(badgeView, blp);

        labelView = new TextView(c);
        labelView.setTextColor(Ui.TEXT);
        labelView.setTextSize(11);
        labelView.setTypeface(Ui.typefaceBold());
        labelView.setLetterSpacing(Ui.SHAPE == Ui.SHAPE_CHAMFER || Ui.SHAPE == Ui.SHAPE_OCT ? 0.04f : 0.015f);
        labelView.setMaxLines(2);
        labelView.setEllipsize(TextUtils.TruncateAt.END);
        labelView.setLineSpacing(0, 1.15f);
        labelView.setIncludeFontPadding(false);
        LayoutParams llp = new LayoutParams(LayoutParams.MATCH_PARENT, LayoutParams.WRAP_CONTENT, Gravity.BOTTOM | Gravity.START);
        addView(labelView, llp);
        ready = true;
        bind(icon, label);
    }

    public boolean isAddMode() {
        return addMode;
    }

    public void bind(String icon, String label) {
        if (addMode) return;
        iconView.setIcon(icon != null && icon.length() > 0 ? icon : "⚡");
        labelView.setText(label != null && label.length() > 0 ? label : "Кнопка");
    }

    public void setEditBadge(boolean show) {
        editBadge = show;
        if (badgeView != null) badgeView.setVisibility(show ? VISIBLE : GONE);
    }

    public void setEditing(boolean on) {
        if (editing == on) return;
        editing = on;
        invalidate();
    }

    public void prepareAsPreview() {
        setClickable(false);
        setFocusable(false);
        setForeground(null);
    }

    public void pulse() {
        animate().cancel();
        setScaleX(0.94f);
        setScaleY(0.94f);
        animate()
                .scaleX(1f)
                .scaleY(1f)
                .setDuration(190)
                .setInterpolator(new OvershootInterpolator(2.4f))
                .start();
    }

    @Override
    protected void drawableStateChanged() {
        super.drawableStateChanged();
        if (!ready || addMode) return;
        boolean pressed = isPressed();
        animate().cancel();
        animate()
                .scaleX(pressed ? 0.95f : 1f)
                .scaleY(pressed ? 0.95f : 1f)
                .setDuration(90)
                .start();
    }

    @Override
    protected void onDraw(Canvas canvas) {
        if (addMode) {
            super.onDraw(canvas);
            return;
        }
        float w = getWidth();
        float h = getHeight();
        if (w <= 0 || h <= 0) return;
        Context c = getContext();

        clipPath.reset();
        DeckBg.pathFor(clipPath, 0, 0, w, h, radius, false);

        bgPaint.setShader(new LinearGradient(0, 0, 0, h, Ui.TILE_HI, Ui.TILE_LO, Shader.TileMode.CLAMP));
        canvas.drawPath(clipPath, bgPaint);
        bgPaint.setShader(null);

        canvas.save();
        canvas.clipPath(clipPath);

        float cx = w * 0.10f;
        float r = Math.max(1f, w * 0.775f);
        int tint = Color.argb(56, Color.red(tileColor), Color.green(tileColor), Color.blue(tileColor));
        RadialGradient rg = new RadialGradient(cx, 0f, r, tint, tint & 0x00FFFFFF, Shader.TileMode.CLAMP);
        Matrix m = new Matrix();
        m.setScale(1f, Math.max(0.05f, 0.72f * h / w), cx, 0f);
        rg.setLocalMatrix(m);
        tintPaint.setShader(rg);
        canvas.drawRect(0, 0, w, h, tintPaint);
        tintPaint.setShader(null);

        DeckBg.pattern(canvas, dotPaint, w, h);
        canvas.restore();

        int borderColor = Ui.STROKE;
        if (Ui.SHAPE == Ui.SHAPE_TUBE) borderColor = Ui.alpha(Ui.ACCENT, 0x80);
        else if (Ui.SHAPE == Ui.SHAPE_OCT) borderColor = Ui.alpha(Ui.ACCENT, 0x6B);
        borderPaint.setStyle(Paint.Style.STROKE);
        borderPaint.setStrokeWidth(Math.max(1f, density));
        borderPaint.setColor(borderColor);
        float inset = borderPaint.getStrokeWidth() / 2f;
        DeckBg.pathFor(borderPath, inset, inset, w - inset * 2f, h - inset * 2f, radius, false);
        canvas.drawPath(borderPath, borderPaint);
        DeckBg.decorate(canvas, borderPaint, inset, inset, w - inset * 2f, h - inset * 2f, radius, false,
                Ui.alpha(Ui.ACCENT, 200), Ui.alpha(Ui.ACCENT, 70));

        if (!editing) {
            float sq = Ui.dp(c, 4);
            float sg = Ui.dp(c, 2);
            float right = w - Ui.dp(c, 12);
            float top = Ui.dp(c, 12);
            float left = right - sq * 2f - sg;
            float cr = Math.max(1f, density);
            miniPaint.setColor(tileColor);
            miniPaint.setAlpha(255);
            canvas.drawRoundRect(left, top, left + sq, top + sq, cr, cr, miniPaint);
            miniPaint.setAlpha(82);
            canvas.drawRoundRect(left + sq + sg, top, left + sq * 2f + sg, top + sq, cr, cr, miniPaint);
            canvas.drawRoundRect(left, top + sq + sg, left + sq, top + sq * 2f + sg, cr, cr, miniPaint);
            miniPaint.setAlpha(255);
            canvas.drawRoundRect(left + sq + sg, top + sq + sg, left + sq * 2f + sg, top + sq * 2f + sg, cr, cr, miniPaint);
        }
    }
}
