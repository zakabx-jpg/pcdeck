package ru.pcdeck.app;

import android.content.Context;
import android.content.res.ColorStateList;
import android.content.res.Configuration;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.RippleDrawable;
import android.os.Bundle;
import android.text.TextUtils;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.View;
import android.widget.ImageButton;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.TextView;

import java.util.List;

public class ProfilesDialog extends SheetDialog {
    public interface Listener {
        void onSwitchProfile(String id);
        void onRenameProfile(String id);
        void onDeleteProfile(String id);
        void onNewProfile();
    }

    private final Listener listener;
    private final ButtonStore store;
    private LinearLayout list;
    private TextView btnNew;
    private String pendingDeleteId = null;

    public ProfilesDialog(Context c, Listener l) {
        super(c, fractionFor(c));
        this.listener = l;
        this.store = new ButtonStore(c);
    }

    private static float fractionFor(Context c) {
        boolean land = c.getResources().getConfiguration().orientation == Configuration.ORIENTATION_LANDSCAPE;
        return land ? 0.9f : 0.72f;
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.dialog_profiles);
        applyHeight();

        final Context ctx = getContext();
        View close = findViewById(R.id.btnProfilesClose);
        close.setBackground(Ui.smallIconButtonBg(ctx));
        close.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                dismiss();
            }
        });
        list = (LinearLayout) findViewById(R.id.profilesList);
        btnNew = (TextView) findViewById(R.id.btnProfileNew);
        btnNew.setBackground(Ui.buttonBg(ctx, Ui.BTN_ACCENT));
        btnNew.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                if (listener != null) listener.onNewProfile();
            }
        });
        View done = findViewById(R.id.btnProfilesDone);
        done.setBackground(Ui.buttonBg(ctx, Ui.BTN_GHOST));
        done.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                dismiss();
            }
        });
        refresh();
    }

    public void refresh() {
        if (list == null) return;
        Context ctx = getContext();
        list.removeAllViews();
        List<DeckProfile> profiles = store.loadProfiles();
        String activeId = store.getActiveProfileId();
        if (pendingDeleteId != null) {
            boolean stillThere = false;
            for (DeckProfile p : profiles) {
                if (pendingDeleteId.equals(p.id)) {
                    stillThere = true;
                    break;
                }
            }
            if (!stillThere) pendingDeleteId = null;
        }
        int count = profiles.size();
        for (int i = 0; i < count; i++) {
            final DeckProfile p = profiles.get(i);
            if (p.id != null && p.id.equals(pendingDeleteId)) {
                list.addView(buildConfirmRow(ctx, p));
            } else {
                boolean active = p.id != null && p.id.equals(activeId);
                list.addView(buildRow(ctx, p, count, active));
            }
        }
        if (count <= 1) {
            TextView note = new TextView(ctx);
            note.setText("Единственный профиль удалить нельзя — создайте новый, чтобы переключаться между сценариями.");
            note.setTextColor(Ui.TEXT_MUTED);
            note.setTextSize(TypedValue.COMPLEX_UNIT_SP, 11f);
            note.setTypeface(Ui.typeface());
            note.setLineSpacing(Ui.dp(ctx, 1), 1f);
            note.setPadding(Ui.dp(ctx, 4), Ui.dp(ctx, 2), Ui.dp(ctx, 4), 0);
            list.addView(note);
        }
    }

    private View buildRow(final Context ctx, final DeckProfile p, int count, boolean active) {
        LinearLayout row = new LinearLayout(ctx);
        row.setOrientation(LinearLayout.HORIZONTAL);
        row.setGravity(Gravity.CENTER_VERTICAL);
        row.setMinimumHeight(Ui.dp(ctx, 58));
        row.setPadding(Ui.dp(ctx, 10), Ui.dp(ctx, 8), Ui.dp(ctx, 8), Ui.dp(ctx, 8));
        row.setClickable(true);
        row.setFocusable(true);
        row.setContentDescription("Профиль " + p.name);
        row.setBackground(new RippleDrawable(ColorStateList.valueOf(0x2EFFFFFF), rowBg(ctx, active), null));
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT);
        lp.bottomMargin = Ui.dp(ctx, 8);
        row.setLayoutParams(lp);

        LinearLayout texts = new LinearLayout(ctx);
        texts.setOrientation(LinearLayout.VERTICAL);
        LinearLayout.LayoutParams tLp = new LinearLayout.LayoutParams(
                0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f);
        tLp.leftMargin = Ui.dp(ctx, 4);
        texts.setLayoutParams(tLp);

        TextView name = new TextView(ctx);
        name.setText(p.name);
        name.setTextColor(Ui.TEXT);
        name.setTextSize(TypedValue.COMPLEX_UNIT_SP, 14.5f);
        name.setTypeface(Ui.typefaceBold());
        name.setSingleLine(true);
        name.setEllipsize(TextUtils.TruncateAt.END);
        texts.addView(name);

        TextView hint = new TextView(ctx);
        hint.setText((active ? "Активный · " : "") + profileHint(p));
        hint.setTextColor(Ui.TEXT_SECONDARY);
        hint.setTextSize(TypedValue.COMPLEX_UNIT_SP, 11f);
        hint.setTypeface(Ui.typeface());
        hint.setSingleLine(true);
        hint.setEllipsize(TextUtils.TruncateAt.END);
        hint.setPadding(0, Ui.dp(ctx, 2), 0, 0);
        texts.addView(hint);
        row.addView(texts);

        ImageButton edit = new ImageButton(ctx);
        edit.setLayoutParams(new LinearLayout.LayoutParams(Ui.dp(ctx, 36), Ui.dp(ctx, 36)));
        edit.setScaleType(ImageView.ScaleType.FIT_CENTER);
        edit.setPadding(Ui.dp(ctx, 10), Ui.dp(ctx, 10), Ui.dp(ctx, 10), Ui.dp(ctx, 10));
        edit.setImageResource(R.drawable.ic_edit);
        edit.setImageTintList(ColorStateList.valueOf(Ui.TEXT_SECONDARY));
        edit.setBackground(smallBtnBg(ctx, false));
        edit.setContentDescription("Переименовать профиль " + p.name);
        edit.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                pendingDeleteId = null;
                if (listener != null) listener.onRenameProfile(p.id);
            }
        });
        row.addView(edit);

        if (count > 1) {
            ImageButton del = new ImageButton(ctx);
            LinearLayout.LayoutParams dLp = new LinearLayout.LayoutParams(Ui.dp(ctx, 36), Ui.dp(ctx, 36));
            dLp.leftMargin = Ui.dp(ctx, 6);
            del.setLayoutParams(dLp);
            del.setScaleType(ImageView.ScaleType.FIT_CENTER);
            del.setPadding(Ui.dp(ctx, 10), Ui.dp(ctx, 10), Ui.dp(ctx, 10), Ui.dp(ctx, 10));
            del.setImageResource(R.drawable.ic_trash);
            del.setImageTintList(ColorStateList.valueOf(Ui.DANGER));
            del.setBackground(smallBtnBg(ctx, true));
            del.setContentDescription("Удалить профиль " + p.name);
            del.setOnClickListener(new View.OnClickListener() {
                @Override
                public void onClick(View v) {
                    pendingDeleteId = p.id;
                    refresh();
                }
            });
            row.addView(del);
        }

        row.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                pendingDeleteId = null;
                if (listener != null) listener.onSwitchProfile(p.id);
            }
        });
        return row;
    }

    private View buildConfirmRow(final Context ctx, final DeckProfile p) {
        LinearLayout row = new LinearLayout(ctx);
        row.setOrientation(LinearLayout.VERTICAL);
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT);
        lp.bottomMargin = Ui.dp(ctx, 8);
        row.setLayoutParams(lp);
        int sw = Math.max(1, Ui.dp(ctx, 1));
        row.setBackground(new DeckBg(Ui.dp(ctx, 20), Ui.FIELD)
                .tint(Ui.alpha(Ui.DANGER, 0x14), Ui.alpha(Ui.DANGER, 0x06))
                .stroke(sw, Ui.alpha(Ui.DANGER, 0x66))
                .decorate(Ui.alpha(Ui.ACCENT, 200), Ui.alpha(Ui.ACCENT, 80)));
        row.setPadding(Ui.dp(ctx, 14), Ui.dp(ctx, 12), Ui.dp(ctx, 14), Ui.dp(ctx, 12));

        TextView title = new TextView(ctx);
        title.setText("Удалить профиль «" + p.name + "»?");
        title.setTextColor(Ui.TEXT);
        title.setTextSize(TypedValue.COMPLEX_UNIT_SP, 13.5f);
        title.setTypeface(Ui.typefaceBold());
        row.addView(title);

        TextView sub = new TextView(ctx);
        sub.setText("Свои кнопки и порядок плиток этого профиля будут удалены.");
        sub.setTextColor(Ui.TEXT_SECONDARY);
        sub.setTextSize(TypedValue.COMPLEX_UNIT_SP, 11f);
        sub.setTypeface(Ui.typeface());
        sub.setLineSpacing(Ui.dp(ctx, 1), 1f);
        sub.setPadding(0, Ui.dp(ctx, 4), 0, Ui.dp(ctx, 10));
        row.addView(sub);

        LinearLayout actions = new LinearLayout(ctx);
        actions.setOrientation(LinearLayout.HORIZONTAL);
        actions.setGravity(Gravity.CENTER_VERTICAL);

        TextView cancel = confirmButton(ctx, "ОТМЕНА", Ui.TEXT_SECONDARY);
        cancel.setLayoutParams(new LinearLayout.LayoutParams(
                0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f));
        cancel.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                pendingDeleteId = null;
                refresh();
            }
        });
        actions.addView(cancel);

        TextView del = confirmButton(ctx, "УДАЛИТЬ", Ui.DANGER);
        LinearLayout.LayoutParams dLp = new LinearLayout.LayoutParams(
                0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f);
        dLp.leftMargin = Ui.dp(ctx, 8);
        del.setLayoutParams(dLp);
        del.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                pendingDeleteId = null;
                if (listener != null) listener.onDeleteProfile(p.id);
            }
        });
        actions.addView(del);
        row.addView(actions);
        return row;
    }

    private static TextView confirmButton(Context ctx, String label, int textColor) {
        TextView b = new TextView(ctx);
        b.setText(label);
        b.setGravity(Gravity.CENTER);
        b.setTextSize(TypedValue.COMPLEX_UNIT_SP, 11.5f);
        b.setTypeface(Ui.typefaceBold());
        b.setLetterSpacing(0.1f);
        b.setMinHeight(Ui.dp(ctx, 42));
        b.setPadding(Ui.dp(ctx, 12), Ui.dp(ctx, 10), Ui.dp(ctx, 12), Ui.dp(ctx, 10));
        b.setTextColor(textColor);
        b.setBackground(Ui.buttonBg(ctx, Ui.BTN_GHOST));
        b.setClickable(true);
        b.setFocusable(true);
        return b;
    }

    private static Drawable smallBtnBg(Context ctx, boolean danger) {
        int sw = Math.max(1, Ui.dp(ctx, 1));
        DeckBg g = new DeckBg(Ui.dp(ctx, 10), Ui.SURFACE)
                .stroke(sw, danger ? Ui.alpha(Ui.DANGER, 0x66) : Ui.STROKE)
                .decorate(Ui.alpha(Ui.ACCENT, 200), Ui.alpha(Ui.ACCENT, 80));
        return new RippleDrawable(ColorStateList.valueOf(0x2EFFFFFF), g, null);
    }

    private static Drawable rowBg(Context ctx, boolean selected) {
        int sw = Math.max(1, Ui.dp(ctx, 1));
        if (selected) {
            return new DeckBg(Ui.dp(ctx, 20), Ui.FIELD)
                    .tint(Ui.alpha(Ui.ACCENT, 0x1F), Ui.alpha(Ui.ACCENT, 0x08))
                    .stroke(sw, Ui.alpha(Ui.ACCENT, 0x9E))
                    .decorate(Ui.alpha(Ui.ACCENT, 200), Ui.alpha(Ui.ACCENT, 90));
        }
        return new DeckBg(Ui.dp(ctx, 20), Ui.FIELD)
                .stroke(sw, Ui.STROKE2)
                .decorate(Ui.alpha(Ui.ACCENT, 200), Ui.alpha(Ui.ACCENT, 80));
    }

    private static String profileHint(DeckProfile p) {
        int n = p.buttons != null ? p.buttons.size() : 0;
        if (n <= 0) return "нет своих кнопок";
        int mod100 = n % 100;
        int mod10 = n % 10;
        String word;
        if (mod100 >= 11 && mod100 <= 14) word = "кнопок";
        else if (mod10 == 1) word = "кнопка";
        else if (mod10 >= 2 && mod10 <= 4) word = "кнопки";
        else word = "кнопок";
        return n + " " + word;
    }
}
