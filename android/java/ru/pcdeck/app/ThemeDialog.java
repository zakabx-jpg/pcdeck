package ru.pcdeck.app;

import android.content.Context;
import android.content.res.ColorStateList;
import android.graphics.Typeface;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.RippleDrawable;
import android.os.Bundle;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.View;
import android.view.Window;
import android.view.WindowManager;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.TextView;

public class ThemeDialog extends SheetDialog {
    public interface Listener {
        void onThemeSelected(String id);
    }

    private final Listener listener;

    public ThemeDialog(Context c, Listener l) {
        super(c, 0.6f);
        this.listener = l;
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.dialog_theme);
        Window win = getWindow();
        if (win != null) {
            WindowManager.LayoutParams lp = win.getAttributes();
            lp.width = WindowManager.LayoutParams.MATCH_PARENT;
            lp.height = WindowManager.LayoutParams.WRAP_CONTENT;
            lp.gravity = Gravity.BOTTOM;
            lp.dimAmount = 0.72f;
            win.setAttributes(lp);
        }

        final Context ctx = getContext();
        View btnClose = findViewById(R.id.btnThemeClose);
        btnClose.setBackground(Ui.smallIconButtonBg(ctx));
        btnClose.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                dismiss();
            }
        });

        LinearLayout list = findViewById(R.id.themeList);
        final String current = Ui.themeId();
        for (int i = 0; i < Ui.THEMES.length; i++) {
            final String id = Ui.THEMES[i];
            int accent = Ui.THEME_ACCENTS[i];
            boolean selected = id.equals(current);

            LinearLayout row = new LinearLayout(ctx);
            row.setOrientation(LinearLayout.HORIZONTAL);
            row.setGravity(Gravity.CENTER_VERTICAL);
            row.setMinimumHeight(Ui.dp(ctx, 58));
            row.setPadding(Ui.dp(ctx, 12), Ui.dp(ctx, 9), Ui.dp(ctx, 12), Ui.dp(ctx, 9));
            row.setClickable(true);
            row.setFocusable(true);
            row.setContentDescription("Тема " + Ui.THEME_NAMES[i]);
            Drawable bg = rowBg(ctx, selected);
            row.setBackground(new RippleDrawable(ColorStateList.valueOf(0x2EFFFFFF), bg, null));
            LinearLayout.LayoutParams rowLp = new LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT);
            rowLp.bottomMargin = Ui.dp(ctx, 8);
            row.setLayoutParams(rowLp);

            View swatch = new View(ctx);
            swatch.setLayoutParams(new LinearLayout.LayoutParams(Ui.dp(ctx, 26), Ui.dp(ctx, 26)));
            swatch.setBackground(Ui.swatchDrawable(ctx, accent, selected));
            row.addView(swatch);

            Typeface normal = Typeface.create(Ui.themeFontFamily(id), Typeface.NORMAL);
            Typeface bold = Typeface.create(Ui.themeFontFamily(id), Typeface.BOLD);

            LinearLayout texts = new LinearLayout(ctx);
            texts.setOrientation(LinearLayout.VERTICAL);
            LinearLayout.LayoutParams tLp = new LinearLayout.LayoutParams(
                    0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f);
            tLp.leftMargin = Ui.dp(ctx, 12);
            texts.setLayoutParams(tLp);

            TextView name = new TextView(ctx);
            name.setText(Ui.THEME_NAMES[i]);
            name.setTextColor(Ui.TEXT);
            name.setTextSize(TypedValue.COMPLEX_UNIT_SP, 15f);
            name.setTypeface(bold);
            texts.addView(name);

            TextView hint = new TextView(ctx);
            hint.setText(Ui.THEME_HINTS[i]);
            hint.setTextColor(Ui.TEXT_SECONDARY);
            hint.setTextSize(TypedValue.COMPLEX_UNIT_SP, 11f);
            hint.setTypeface(normal);
            hint.setLineSpacing(Ui.dp(ctx, 1), 1f);
            texts.addView(hint);
            row.addView(texts);

            ImageView check = new ImageView(ctx);
            LinearLayout.LayoutParams cLp = new LinearLayout.LayoutParams(Ui.dp(ctx, 20), Ui.dp(ctx, 20));
            cLp.leftMargin = Ui.dp(ctx, 8);
            check.setLayoutParams(cLp);
            check.setScaleType(ImageView.ScaleType.FIT_CENTER);
            check.setPadding(Ui.dp(ctx, 2), Ui.dp(ctx, 2), Ui.dp(ctx, 2), Ui.dp(ctx, 2));
            check.setImageResource(R.drawable.ic_check);
            check.setColorFilter(accent);
            check.setVisibility(selected ? View.VISIBLE : View.INVISIBLE);
            row.addView(check);

            row.setOnClickListener(new View.OnClickListener() {
                @Override
                public void onClick(View v) {
                    dismiss();
                    if (listener != null) listener.onThemeSelected(id);
                }
            });
            list.addView(row);
        }
    }

    private static Drawable rowBg(Context ctx, boolean selected) {
        DeckBg g;
        int sw = Math.max(1, Ui.dp(ctx, 1));
        if (selected) {
            g = new DeckBg(Ui.dp(ctx, 20), Ui.FIELD)
                    .tint(Ui.alpha(Ui.ACCENT, 0x1F), Ui.alpha(Ui.ACCENT, 0x08))
                    .stroke(sw, Ui.alpha(Ui.ACCENT, 0x9E))
                    .decorate(Ui.alpha(Ui.ACCENT, 200), Ui.alpha(Ui.ACCENT, 90));
        } else {
            g = new DeckBg(Ui.dp(ctx, 20), Ui.FIELD)
                    .stroke(sw, Ui.STROKE2)
                    .decorate(Ui.alpha(Ui.ACCENT, 200), Ui.alpha(Ui.ACCENT, 80));
        }
        return g;
    }
}
