package ru.pcdeck.app;

import android.content.Context;
import android.content.res.ColorStateList;
import android.content.res.Configuration;
import android.graphics.Typeface;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.RippleDrawable;
import android.os.Bundle;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.View;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.TextView;

public class SettingsDialog extends SheetDialog {
    public interface Listener {
        void onThemeSelected(String id);
        void onTileSizeSelected(int size);
        void onOpenProfiles();
        void onOpenConnection();
    }

    private static final String[] SIZE_NAMES = { "Мелкие", "Средние", "Крупные" };

    private final Listener listener;
    private final String connectionSummary;
    private final String profilesSummary;
    private final View[] sizeButtons = new View[3];
    private int selectedSize;

    public SettingsDialog(Context c, int tileSize, String connectionSummary, String profilesSummary, Listener l) {
        super(c, fractionFor(c));
        this.listener = l;
        this.selectedSize = ButtonStore.normalizeTileSize(tileSize);
        this.connectionSummary = connectionSummary;
        this.profilesSummary = profilesSummary;
    }

    private static float fractionFor(Context c) {
        boolean land = c.getResources().getConfiguration().orientation == Configuration.ORIENTATION_LANDSCAPE;
        return land ? 0.92f : 0.78f;
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.dialog_settings);
        applyHeight();

        final Context ctx = getContext();
        View btnClose = findViewById(R.id.btnSettingsClose);
        btnClose.setBackground(Ui.smallIconButtonBg(ctx));
        btnClose.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                dismiss();
            }
        });

        buildSizeRow(ctx);
        buildThemeList(ctx);

        View profilesRow = findViewById(R.id.profilesRow);
        TextView profilesHint = findViewById(R.id.profilesHint);
        if (profilesSummary != null && profilesSummary.length() > 0) {
            profilesHint.setText(profilesSummary);
        }
        Drawable profilesBg = rowBg(ctx, false);
        profilesRow.setBackground(new RippleDrawable(ColorStateList.valueOf(0x2EFFFFFF), profilesBg, null));
        profilesRow.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                dismiss();
                if (listener != null) listener.onOpenProfiles();
            }
        });

        View connectRow = findViewById(R.id.connectRow);
        TextView connectHint = findViewById(R.id.connectHint);
        if (connectionSummary != null && connectionSummary.length() > 0) {
            connectHint.setText(connectionSummary);
        }
        Drawable connBg = rowBg(ctx, false);
        connectRow.setBackground(new RippleDrawable(ColorStateList.valueOf(0x2EFFFFFF), connBg, null));
        connectRow.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                dismiss();
                if (listener != null) listener.onOpenConnection();
            }
        });
    }

    private void buildSizeRow(final Context ctx) {
        LinearLayout sizeRow = findViewById(R.id.sizeRow);
        for (int i = 0; i < SIZE_NAMES.length; i++) {
            final int size = i;
            TextView chip = new TextView(ctx);
            chip.setText(SIZE_NAMES[i]);
            chip.setGravity(Gravity.CENTER);
            chip.setTextSize(TypedValue.COMPLEX_UNIT_SP, 12f);
            chip.setTypeface(Ui.typefaceBold());
            chip.setLetterSpacing(0.04f);
            chip.setMinHeight(Ui.dp(ctx, 46));
            chip.setPadding(Ui.dp(ctx, 6), Ui.dp(ctx, 10), Ui.dp(ctx, 6), Ui.dp(ctx, 10));
            chip.setClickable(true);
            chip.setFocusable(true);
            chip.setContentDescription("Размер плиток: " + SIZE_NAMES[i]);
            LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(
                    0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f);
            if (i > 0) lp.leftMargin = Ui.dp(ctx, 8);
            chip.setLayoutParams(lp);
            chip.setOnClickListener(new View.OnClickListener() {
                @Override
                public void onClick(View v) {
                    selectSize(size, true);
                }
            });
            sizeButtons[i] = chip;
            sizeRow.addView(chip);
        }
        refreshSizeButtons(ctx);
    }

    private void selectSize(int size, boolean notify) {
        int next = ButtonStore.normalizeTileSize(size);
        if (selectedSize == next) return;
        selectedSize = next;
        refreshSizeButtons(getContext());
        if (notify && listener != null) listener.onTileSizeSelected(next);
    }

    private void refreshSizeButtons(Context ctx) {
        for (int i = 0; i < sizeButtons.length; i++) {
            View chip = sizeButtons[i];
            if (chip == null) continue;
            boolean selected = i == selectedSize;
            Drawable bg = sizeBg(ctx, selected);
            chip.setBackground(new RippleDrawable(ColorStateList.valueOf(0x2EFFFFFF), bg, null));
            ((TextView) chip).setTextColor(selected ? Ui.TEXT : Ui.TEXT_SECONDARY);
        }
    }

    private static Drawable sizeBg(Context ctx, boolean selected) {
        DeckBg g;
        int sw = Math.max(1, Ui.dp(ctx, 1));
        if (selected) {
            g = new DeckBg(Ui.dp(ctx, 14), Ui.FIELD)
                    .tint(Ui.alpha(Ui.ACCENT, 0x1F), Ui.alpha(Ui.ACCENT, 0x08))
                    .stroke(sw, Ui.alpha(Ui.ACCENT, 0x9E))
                    .decorate(Ui.alpha(Ui.ACCENT, 200), Ui.alpha(Ui.ACCENT, 90));
        } else {
            g = new DeckBg(Ui.dp(ctx, 14), Ui.FIELD)
                    .stroke(sw, Ui.STROKE2)
                    .decorate(Ui.alpha(Ui.ACCENT, 200), Ui.alpha(Ui.ACCENT, 80));
        }
        return g;
    }

    private void buildThemeList(final Context ctx) {
        LinearLayout list = findViewById(R.id.themeList);
        boolean landscape = ctx.getResources().getConfiguration().orientation == Configuration.ORIENTATION_LANDSCAPE;
        LinearLayout[] columns = null;
        if (landscape) {
            list.setOrientation(LinearLayout.HORIZONTAL);
            columns = new LinearLayout[2];
            for (int col = 0; col < 2; col++) {
                LinearLayout column = new LinearLayout(ctx);
                column.setOrientation(LinearLayout.VERTICAL);
                LinearLayout.LayoutParams clp = new LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f);
                if (col == 1) clp.leftMargin = Ui.dp(ctx, 8);
                column.setLayoutParams(clp);
                columns[col] = column;
                list.addView(column);
            }
        }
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
            if (columns == null) {
                list.addView(row);
            } else {
                columns[i % 2].addView(row);
            }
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
