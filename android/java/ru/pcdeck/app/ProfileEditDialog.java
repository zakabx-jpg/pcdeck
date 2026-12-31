package ru.pcdeck.app;

import android.content.Context;
import android.content.res.ColorStateList;
import android.content.res.Configuration;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.RippleDrawable;
import android.os.Bundle;
import android.text.Editable;
import android.text.TextWatcher;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.KeyEvent;
import android.view.View;
import android.view.WindowManager;
import android.view.inputmethod.EditorInfo;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.TextView;

public class ProfileEditDialog extends SheetDialog {
    public interface Listener {
        void onSaved(String name, boolean copyCurrent);
    }

    private final String profileId;
    private final String initialName;
    private final boolean createMode;
    private final Listener listener;
    private final ButtonStore store;

    private EditText etName;
    private TextView errorView;
    private TextView titleView;
    private View sourceSection;
    private TextView srcEmpty;
    private TextView srcCopy;
    private TextView btnSave;
    private boolean copyCurrent = false;

    public ProfileEditDialog(Context c, String profileId, String initialName, Listener l) {
        super(c, fractionFor(c));
        this.profileId = profileId;
        this.createMode = profileId == null;
        this.initialName = initialName != null ? initialName : "";
        this.listener = l;
        this.store = new ButtonStore(c);
    }

    private static float fractionFor(Context c) {
        boolean land = c.getResources().getConfiguration().orientation == Configuration.ORIENTATION_LANDSCAPE;
        return land ? 0.9f : 0.68f;
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.dialog_profile_edit);
        applyHeight();

        android.view.Window w = getWindow();
        if (w != null) {
            w.setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE
                    | WindowManager.LayoutParams.SOFT_INPUT_STATE_ALWAYS_HIDDEN);
        }

        final Context ctx = getContext();
        etName = (EditText) findViewById(R.id.etProfileName);
        errorView = (TextView) findViewById(R.id.profileError);
        titleView = (TextView) findViewById(R.id.profileTitle);
        sourceSection = findViewById(R.id.profileSourceSection);
        btnSave = (TextView) findViewById(R.id.btnProfileSave);
        View btnCancel = findViewById(R.id.btnProfileCancel);

        etName.setBackground(Ui.inputBg(ctx));
        errorView.setBackground(Ui.formErrorBg(ctx));
        btnCancel.setBackground(Ui.buttonBg(ctx, Ui.BTN_GHOST));
        btnSave.setBackground(Ui.buttonBg(ctx, Ui.BTN_ACCENT));

        titleView.setText(createMode ? "Новый профиль" : "Переименовать профиль");
        btnSave.setText(createMode ? "СОЗДАТЬ" : "СОХРАНИТЬ");
        sourceSection.setVisibility(createMode ? View.VISIBLE : View.GONE);

        etName.setText(initialName);
        etName.setSelection(etName.getText().length());

        if (createMode) buildSourceRow(ctx);

        etName.addTextChangedListener(new TextWatcher() {
            @Override
            public void beforeTextChanged(CharSequence s, int start, int count, int after) {
            }

            @Override
            public void onTextChanged(CharSequence s, int start, int before, int count) {
            }

            @Override
            public void afterTextChanged(Editable s) {
                clearError();
            }
        });
        etName.setOnEditorActionListener(new TextView.OnEditorActionListener() {
            @Override
            public boolean onEditorAction(TextView v, int actionId, KeyEvent event) {
                if (actionId == EditorInfo.IME_ACTION_DONE
                        || actionId == EditorInfo.IME_ACTION_GO
                        || (event != null && event.getKeyCode() == KeyEvent.KEYCODE_ENTER
                        && event.getAction() == KeyEvent.ACTION_DOWN)) {
                    attemptSave();
                    return true;
                }
                return false;
            }
        });

        btnCancel.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                dismiss();
            }
        });
        btnSave.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                attemptSave();
            }
        });
    }

    private void buildSourceRow(Context ctx) {
        LinearLayout row = (LinearLayout) findViewById(R.id.profileSourceRow);
        srcEmpty = makeSourceChip(ctx, "Пустой", "Создать пустой профиль");
        srcCopy = makeSourceChip(ctx, "Копия текущего", "Скопировать кнопки и порядок текущего профиля");
        LinearLayout.LayoutParams lp1 = new LinearLayout.LayoutParams(
                0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f);
        LinearLayout.LayoutParams lp2 = new LinearLayout.LayoutParams(
                0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f);
        lp2.leftMargin = Ui.dp(ctx, 8);
        row.addView(srcEmpty, lp1);
        row.addView(srcCopy, lp2);
        srcEmpty.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                setCopyCurrent(false);
            }
        });
        srcCopy.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                setCopyCurrent(true);
            }
        });
        refreshSourceChips();
    }

    private TextView makeSourceChip(Context ctx, String label, String desc) {
        TextView chip = new TextView(ctx);
        chip.setText(label);
        chip.setGravity(Gravity.CENTER);
        chip.setTextSize(TypedValue.COMPLEX_UNIT_SP, 12f);
        chip.setTypeface(Ui.typefaceBold());
        chip.setLetterSpacing(0.04f);
        chip.setMinHeight(Ui.dp(ctx, 46));
        chip.setPadding(Ui.dp(ctx, 6), Ui.dp(ctx, 10), Ui.dp(ctx, 6), Ui.dp(ctx, 10));
        chip.setClickable(true);
        chip.setFocusable(true);
        chip.setContentDescription(desc);
        return chip;
    }

    private void setCopyCurrent(boolean copy) {
        if (copyCurrent == copy) return;
        copyCurrent = copy;
        refreshSourceChips();
    }

    private void refreshSourceChips() {
        if (srcEmpty == null || srcCopy == null) return;
        Context ctx = getContext();
        styleSourceChip(ctx, srcEmpty, !copyCurrent);
        styleSourceChip(ctx, srcCopy, copyCurrent);
    }

    private static void styleSourceChip(Context ctx, TextView chip, boolean selected) {
        Drawable bg = sourceChipBg(ctx, selected);
        chip.setBackground(new RippleDrawable(ColorStateList.valueOf(0x2EFFFFFF), bg, null));
        chip.setTextColor(selected ? Ui.TEXT : Ui.TEXT_SECONDARY);
    }

    private static Drawable sourceChipBg(Context ctx, boolean selected) {
        int sw = Math.max(1, Ui.dp(ctx, 1));
        if (selected) {
            return new DeckBg(Ui.dp(ctx, 14), Ui.FIELD)
                    .tint(Ui.alpha(Ui.ACCENT, 0x1F), Ui.alpha(Ui.ACCENT, 0x08))
                    .stroke(sw, Ui.alpha(Ui.ACCENT, 0x9E))
                    .decorate(Ui.alpha(Ui.ACCENT, 200), Ui.alpha(Ui.ACCENT, 90));
        }
        return new DeckBg(Ui.dp(ctx, 14), Ui.FIELD)
                .stroke(sw, Ui.STROKE2)
                .decorate(Ui.alpha(Ui.ACCENT, 200), Ui.alpha(Ui.ACCENT, 80));
    }

    private void showError(String msg) {
        errorView.setText(msg);
        errorView.setVisibility(View.VISIBLE);
    }

    private void clearError() {
        if (errorView != null && errorView.getVisibility() == View.VISIBLE) {
            errorView.setVisibility(View.GONE);
        }
    }

    private void attemptSave() {
        String raw = etName.getText() != null ? etName.getText().toString() : "";
        String clean = DeckProfile.sanitizeName(raw);
        if (clean.isEmpty()) {
            showError("Введите название профиля");
            return;
        }
        if (store.isProfileNameTaken(clean, profileId)) {
            showError("Профиль с таким названием уже есть");
            return;
        }
        if (listener != null) listener.onSaved(clean, copyCurrent);
        dismiss();
    }
}
