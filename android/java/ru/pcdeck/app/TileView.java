package ru.pcdeck.app;

import android.content.Context;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.GradientDrawable;
import android.text.TextUtils;
import android.view.Gravity;
import android.view.View;
import android.view.animation.OvershootInterpolator;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.TextView;

public class TileView extends FrameLayout {
    private final boolean addMode;
    private boolean ready = false;
    private TextView iconView;
    private TextView labelView;
    private TextView badgeView;

    public TileView(Context c, boolean addMode, String icon, String label, int color) {
        super(c);
        this.addMode = addMode;
        setClickable(true);
        setFocusable(true);
        if (addMode) {
            setBackgroundResource(R.drawable.bg_tile_add);
            LinearLayout box = new LinearLayout(c);
            box.setOrientation(LinearLayout.VERTICAL);
            box.setGravity(Gravity.CENTER);
            TextView plus = new TextView(c);
            plus.setText("+");
            plus.setTextSize(34);
            plus.setTextColor(Ui.TEXT_SECONDARY);
            plus.setTypeface(null, Typeface.BOLD);
            plus.setIncludeFontPadding(false);
            box.addView(plus);
            TextView t = new TextView(c);
            t.setText("Добавить");
            t.setTextSize(13);
            t.setTextColor(Ui.TEXT_SECONDARY);
            t.setPadding(0, Ui.dp(c, 5), 0, 0);
            box.addView(t);
            LayoutParams lp = new LayoutParams(LayoutParams.WRAP_CONTENT, LayoutParams.WRAP_CONTENT, Gravity.CENTER);
            addView(box, lp);
            ready = true;
            return;
        }
        GradientDrawable bg = new GradientDrawable(
                GradientDrawable.Orientation.TL_BR,
                new int[] { Ui.lighten(color, 0.10f), Ui.darken(color, 0.30f) });
        bg.setCornerRadius(Ui.dp(c, 22));
        bg.setStroke(Ui.dp(c, 1), 0x26FFFFFF);
        setBackground(bg);
        Drawable ripple = getResources().getDrawable(R.drawable.tile_ripple, c.getTheme());
        setForeground(ripple);

        int pad = Ui.dp(c, 13);
        setPadding(pad, pad, pad, pad);

        iconView = new TextView(c);
        iconView.setText(icon);
        iconView.setTextSize(29);
        iconView.setIncludeFontPadding(false);
        LayoutParams ilp = new LayoutParams(LayoutParams.WRAP_CONTENT, LayoutParams.WRAP_CONTENT, Gravity.TOP | Gravity.START);
        addView(iconView, ilp);

        badgeView = new TextView(c);
        badgeView.setText("✎");
        badgeView.setTextSize(13);
        badgeView.setTextColor(Color.WHITE);
        badgeView.setGravity(Gravity.CENTER);
        badgeView.setIncludeFontPadding(false);
        badgeView.setBackground(Ui.oval(0x66000000, 0, 0));
        int bs = Ui.dp(c, 25);
        LayoutParams blp = new LayoutParams(bs, bs, Gravity.TOP | Gravity.END);
        badgeView.setVisibility(GONE);
        addView(badgeView, blp);

        labelView = new TextView(c);
        labelView.setText(label);
        labelView.setTextColor(Color.WHITE);
        labelView.setTextSize(13.5f);
        labelView.setTypeface(null, Typeface.BOLD);
        labelView.setMaxLines(2);
        labelView.setEllipsize(TextUtils.TruncateAt.END);
        labelView.setLineSpacing(0, 0.95f);
        labelView.setIncludeFontPadding(false);
        LayoutParams llp = new LayoutParams(LayoutParams.MATCH_PARENT, LayoutParams.WRAP_CONTENT, Gravity.BOTTOM | Gravity.START);
        addView(labelView, llp);
        ready = true;
    }

    public boolean isAddMode() {
        return addMode;
    }

    public void bind(String icon, String label) {
        if (addMode) return;
        iconView.setText(icon != null && icon.length() > 0 ? icon : "⚡");
        labelView.setText(label != null && label.length() > 0 ? label : "Кнопка");
    }

    public void setEditBadge(boolean show) {
        if (badgeView != null) badgeView.setVisibility(show ? VISIBLE : GONE);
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
}
