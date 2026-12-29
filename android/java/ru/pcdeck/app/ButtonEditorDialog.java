package ru.pcdeck.app;

import android.content.Context;
import android.graphics.Typeface;
import android.os.Bundle;
import android.text.Editable;
import android.text.TextUtils;
import android.text.TextWatcher;
import android.view.Gravity;
import android.view.View;
import android.widget.AdapterView;
import android.widget.ArrayAdapter;
import android.widget.EditText;
import android.widget.FrameLayout;
import android.widget.HorizontalScrollView;
import android.widget.LinearLayout;
import android.widget.Spinner;
import android.widget.TextView;
import android.widget.Toast;

import org.json.JSONObject;

import java.util.ArrayList;
import java.util.Iterator;
import java.util.List;
import java.util.Locale;

public class ButtonEditorDialog extends SheetDialog {
    public interface Listener {
        void onSaved(DeckButton button);
        void onDeleted(DeckButton button);
    }

    private static final String[] MOD_NAMES = { "ctrl", "alt", "shift", "win" };
    private static final String[] MOD_LABELS = { "Ctrl", "Alt", "Shift", "Win" };
    private static final String DEFAULT_ICON = "⚡";

    private final DeckButton editing;
    private final boolean serverButton;
    private final Listener listener;

    private EditText etLabel;
    private EditText etTarget;
    private EditText etWindow;
    private EditText etAppWindow;
    private Spinner spAction;
    private Spinner spKey;
    private View paramsRun;
    private View paramsAppHotkey;
    private View paramsHotkey;
    private TextView actionHint;
    private TextView actionLabel;
    private TextView editorTitle;
    private FrameLayout previewWrap;
    private HorizontalScrollView iconScroll;
    private HorizontalScrollView colorScroll;
    private LinearLayout iconRow;
    private LinearLayout colorRow;
    private LinearLayout modRow;

    private final List<String> icons = new ArrayList<>();
    private final List<PixelIconView> iconViews = new ArrayList<>();
    private final List<View> colorViews = new ArrayList<>();
    private final TextView[] modChips = new TextView[4];
    private final boolean[] mods = new boolean[4];

    private String selectedIcon = DEFAULT_ICON;
    private int selectedColor = 0xFF3B82F6;
    private int keyIdx = 0;
    private ActionCatalog.Spec currentSpec;
    private boolean labelTouched = false;
    private boolean iconTouched = false;
    private boolean colorTouched = false;
    private boolean binding = false;

    public ButtonEditorDialog(Context c, DeckButton button, boolean serverButton, Listener l) {
        super(c, 0.93f);
        this.editing = button;
        this.serverButton = serverButton;
        this.listener = l;
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.dialog_button_editor);

        findViews();
        Context ctx = getContext();
        etLabel.setBackground(Ui.inputBg(ctx));
        etTarget.setBackground(Ui.inputBg(ctx));
        etWindow.setBackground(Ui.inputBg(ctx));
        etAppWindow.setBackground(Ui.inputBg(ctx));
        spAction.setBackground(Ui.inputBg(ctx));
        spAction.setPopupBackgroundDrawable(Ui.popupBg(ctx));
        spKey.setBackground(Ui.inputBg(ctx));
        spKey.setPopupBackgroundDrawable(Ui.popupBg(ctx));
        findViewById(R.id.btnCancel).setBackground(Ui.buttonBg(ctx, Ui.BTN_GHOST));
        findViewById(R.id.btnSave).setBackground(Ui.buttonBg(ctx, Ui.BTN_ACCENT));
        editorTitle.setText(editing != null ? "Изменить кнопку" : "Новая кнопка");
        View btnDelete = findViewById(R.id.btnDelete);
        btnDelete.setBackground(Ui.buttonBg(ctx, Ui.BTN_GHOST));
        btnDelete.setVisibility(editing != null && !serverButton ? View.VISIBLE : View.GONE);
        if (serverButton) {
            actionLabel.setVisibility(View.GONE);
            spAction.setVisibility(View.GONE);
        }

        int specIdx;
        if (editing != null) {
            labelTouched = true;
            iconTouched = true;
            colorTouched = true;
            etLabel.setText(editing.label);
            selectedIcon = editing.icon != null && editing.icon.length() > 0 ? editing.icon : DEFAULT_ICON;
            selectedColor = editing.color;
            specIdx = ActionCatalog.indexOfSpec(editing.specId, editing.action, editing.params);
            etTarget.setText(editing.params.optString("target", ""));
            etWindow.setText(editing.params.optString("window", ""));
            etAppWindow.setText(editing.params.optString("window", ""));
            parseHotkeyParams(editing.params);
        } else {
            specIdx = 0;
            ActionCatalog.Spec first = ActionCatalog.SPECS.get(0);
            etLabel.setText(first.defaultLabel);
            selectedIcon = first.defaultIcon;
            selectedColor = first.defaultColor;
        }
        currentSpec = ActionCatalog.SPECS.get(specIdx);

        buildIconChips();
        buildColorSwatches();
        buildModChips();
        setupSpinners();

        binding = true;
        spAction.setSelection(specIdx);
        spKey.setSelection(keyIdx);
        binding = false;

        styleIconChips();
        styleColorSwatches();
        updateModChips();
        updatePreview();

        etLabel.addTextChangedListener(new TextWatcher() {
            @Override
            public void beforeTextChanged(CharSequence s, int start, int count, int after) {
            }

            @Override
            public void onTextChanged(CharSequence s, int start, int before, int count) {
            }

            @Override
            public void afterTextChanged(Editable s) {
                if (binding) return;
                labelTouched = true;
                updatePreview();
            }
        });

        spAction.setOnItemSelectedListener(new AdapterView.OnItemSelectedListener() {
            @Override
            public void onItemSelected(AdapterView<?> parent, View view, int position, long id) {
                if (binding) return;
                ActionCatalog.Spec sp = ActionCatalog.SPECS.get(position);
                if (sp == currentSpec) return;
                applySpec(sp, true);
            }

            @Override
            public void onNothingSelected(AdapterView<?> parent) {
            }
        });

        spKey.setOnItemSelectedListener(new AdapterView.OnItemSelectedListener() {
            @Override
            public void onItemSelected(AdapterView<?> parent, View view, int position, long id) {
                if (binding) return;
                keyIdx = position;
            }

            @Override
            public void onNothingSelected(AdapterView<?> parent) {
            }
        });

        findViewById(R.id.btnCancel).setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                dismiss();
            }
        });
        findViewById(R.id.btnSave).setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                save();
            }
        });
        btnDelete.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                if (editing != null) listener.onDeleted(editing);
                dismiss();
            }
        });

        applySpec(currentSpec, false);
        scrollIconIntoView();
        scrollColorIntoView();
        applyHeight();
    }

    private void findViews() {
        etLabel = findViewById(R.id.etLabel);
        etTarget = findViewById(R.id.etTarget);
        etWindow = findViewById(R.id.etWindow);
        etAppWindow = findViewById(R.id.etAppWindow);
        spAction = findViewById(R.id.spAction);
        spKey = findViewById(R.id.spKey);
        paramsRun = findViewById(R.id.paramsRun);
        paramsAppHotkey = findViewById(R.id.paramsAppHotkey);
        paramsHotkey = findViewById(R.id.paramsHotkey);
        actionHint = findViewById(R.id.actionHint);
        actionLabel = findViewById(R.id.tvActionLabel);
        editorTitle = findViewById(R.id.editorTitle);
        previewWrap = findViewById(R.id.previewWrap);
        iconScroll = findViewById(R.id.iconScroll);
        colorScroll = findViewById(R.id.colorScroll);
        iconRow = findViewById(R.id.iconRow);
        colorRow = findViewById(R.id.colorRow);
        modRow = findViewById(R.id.modRow);
    }

    private void setupSpinners() {
        ArrayAdapter<String> actionAdapter = new ArrayAdapter<>(
                getContext(), R.layout.item_spinner_selected, ActionCatalog.specTitles());
        actionAdapter.setDropDownViewResource(R.layout.item_spinner_dropdown);
        spAction.setAdapter(actionAdapter);

        ArrayAdapter<String> keyAdapter = new ArrayAdapter<>(
                getContext(), R.layout.item_spinner_selected, ActionCatalog.keyLabels());
        keyAdapter.setDropDownViewResource(R.layout.item_spinner_dropdown);
        spKey.setAdapter(keyAdapter);
    }

    private void parseHotkeyParams(JSONObject params) {
        String modsStr = params.optString("mods", "");
        if (modsStr.length() > 0) {
            String[] parts = modsStr.split(",");
            for (String part : parts) {
                String m = part.trim().toLowerCase(Locale.US);
                for (int i = 0; i < MOD_NAMES.length; i++) {
                    if (MOD_NAMES[i].equals(m)) mods[i] = true;
                }
            }
        }
        String key = params.optString("key", "M");
        if (key.length() == 0) key = "M";
        keyIdx = ActionCatalog.keyIndex(key.toUpperCase(Locale.US));
    }

    private void buildIconChips() {
        icons.addAll(ActionCatalog.iconChoices());
        if (selectedIcon != null && selectedIcon.length() > 0 && !icons.contains(selectedIcon)) {
            icons.add(0, selectedIcon);
        }
        int chip = Ui.dp(getContext(), 44);
        int gap = Ui.dp(getContext(), 8);
        int pad = Ui.dp(getContext(), 12);
        for (final String icon : icons) {
            PixelIconView pv = new PixelIconView(getContext());
            pv.setIcon(icon);
            pv.setTag(icon);
            pv.setPadding(pad, pad, pad, pad);
            LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(chip, chip);
            lp.rightMargin = gap;
            pv.setLayoutParams(lp);
            pv.setOnClickListener(new View.OnClickListener() {
                @Override
                public void onClick(View v) {
                    selectIcon(icon, true);
                }
            });
            iconRow.addView(pv);
            iconViews.add(pv);
        }
    }

    private void buildColorSwatches() {
        int sw = Ui.dp(getContext(), 30);
        int gap = Ui.dp(getContext(), 10);
        for (final int color : Ui.PALETTE) {
            View v = new View(getContext());
            LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(sw, sw);
            lp.rightMargin = gap;
            v.setLayoutParams(lp);
            v.setTag(color);
            v.setOnClickListener(new View.OnClickListener() {
                @Override
                public void onClick(View view) {
                    selectColor(color, true);
                }
            });
            colorRow.addView(v);
            colorViews.add(v);
        }
    }

    private void buildModChips() {
        int h = Ui.dp(getContext(), 42);
        int gap = Ui.dp(getContext(), 8);
        for (int i = 0; i < 4; i++) {
            final int idx = i;
            TextView tv = new TextView(getContext());
            tv.setText(MOD_LABELS[i]);
            tv.setTextSize(12);
            tv.setTypeface(Ui.typefaceBold());
            tv.setLetterSpacing(0.08f);
            tv.setGravity(Gravity.CENTER);
            LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(0, h, 1f);
            if (i > 0) lp.leftMargin = gap;
            tv.setLayoutParams(lp);
            tv.setOnClickListener(new View.OnClickListener() {
                @Override
                public void onClick(View v) {
                    mods[idx] = !mods[idx];
                    updateModChips();
                }
            });
            modRow.addView(tv);
            modChips[i] = tv;
        }
    }

    private void updateModChips() {
        int radius = Ui.dp(getContext(), 12);
        int sw = Math.max(1, Ui.dp(getContext(), 1));
        for (int i = 0; i < 4; i++) {
            TextView tv = modChips[i];
            if (tv == null) continue;
            if (mods[i]) {
                tv.setBackground(Ui.rounded(Ui.ACCENT, radius));
                tv.setTextColor(Ui.ON_ACCENT);
            } else {
                tv.setBackground(Ui.roundedStroke(Ui.FIELD, radius, sw, Ui.STROKE));
                tv.setTextColor(Ui.TEXT);
            }
        }
    }

    private boolean anyMod() {
        for (boolean m : mods) if (m) return true;
        return false;
    }

    private void styleIconChips() {
        int radius = Ui.dp(getContext(), 12);
        int stroke = Math.max(1, Ui.dp(getContext(), 1));
        for (PixelIconView pv : iconViews) {
            boolean sel = String.valueOf(pv.getTag()).equals(selectedIcon);
            if (sel) {
                pv.setBackground(Ui.roundedStroke(Ui.alpha(Ui.ACCENT, 0x1F), radius, stroke, Ui.alpha(Ui.ACCENT, 0xA6)));
                pv.setColor(Ui.ACCENT);
            } else {
                pv.setBackground(Ui.roundedStroke(Ui.FIELD, radius, stroke, Ui.STROKE));
                pv.setColor(Ui.TEXT_SECONDARY);
            }
        }
    }

    private void styleColorSwatches() {
        for (View v : colorViews) {
            int color = (Integer) v.getTag();
            boolean sel = color == selectedColor;
            v.setBackground(Ui.swatchDrawable(getContext(), color, sel));
            float sc = sel ? 1.12f : 1f;
            v.setScaleX(sc);
            v.setScaleY(sc);
            v.setAlpha(sel ? 1f : 0.92f);
        }
    }

    private void selectIcon(String icon, boolean user) {
        if (icon == null || icon.length() == 0) icon = DEFAULT_ICON;
        selectedIcon = icon;
        if (user) iconTouched = true;
        styleIconChips();
        scrollIconIntoView();
        updatePreview();
    }

    private void selectColor(int color, boolean user) {
        selectedColor = color;
        if (user) colorTouched = true;
        styleColorSwatches();
        scrollColorIntoView();
        updatePreview();
    }

    private void scrollIconIntoView() {
        View target = null;
        for (PixelIconView pv : iconViews) {
            if (String.valueOf(pv.getTag()).equals(selectedIcon)) {
                target = pv;
                break;
            }
        }
        if (target == null) return;
        final View t = target;
        iconScroll.post(new Runnable() {
            @Override
            public void run() {
                int x = Math.max(0, t.getLeft() - (iconScroll.getWidth() - t.getWidth()) / 2);
                iconScroll.smoothScrollTo(x, 0);
            }
        });
    }

    private void scrollColorIntoView() {
        View target = null;
        for (View v : colorViews) {
            if (((Integer) v.getTag()) == selectedColor) {
                target = v;
                break;
            }
        }
        if (target == null) return;
        final View t = target;
        colorScroll.post(new Runnable() {
            @Override
            public void run() {
                int x = Math.max(0, t.getLeft() - (colorScroll.getWidth() - t.getWidth()) / 2);
                colorScroll.smoothScrollTo(x, 0);
            }
        });
    }

    private void applySpec(ActionCatalog.Spec spec, boolean fromUser) {
        binding = true;
        currentSpec = spec;
        int pos = ActionCatalog.SPECS.indexOf(spec);
        if (spAction.getSelectedItemPosition() != pos) spAction.setSelection(pos);
        if (!labelTouched || etLabel.getText().toString().trim().length() == 0) {
            etLabel.setText(spec.defaultLabel);
        }
        if (!iconTouched) {
            selectedIcon = spec.defaultIcon;
            styleIconChips();
            scrollIconIntoView();
        }
        if (!colorTouched) {
            selectedColor = spec.defaultColor;
            styleColorSwatches();
            scrollColorIntoView();
        }
        if (fromUser && editing == null) {
            if (spec.paramKind == ActionCatalog.KIND_RUN) {
                if (etTarget.getText().toString().trim().length() == 0) etTarget.setText("notepad.exe");
                if (etWindow.getText().toString().trim().length() == 0) etWindow.setText("notepad");
            } else if (spec.paramKind == ActionCatalog.KIND_HOTKEY || spec.paramKind == ActionCatalog.KIND_APP_HOTKEY) {
                if (spec.paramKind == ActionCatalog.KIND_APP_HOTKEY && etAppWindow.getText().toString().trim().length() == 0) {
                    etAppWindow.setText("notepad.exe");
                }
                if (!anyMod()) mods[0] = true;
                if (keyIdx == 0) keyIdx = ActionCatalog.keyIndex("M");
                spKey.setSelection(keyIdx);
            }
        }
        binding = false;
        if (serverButton) {
            paramsRun.setVisibility(View.GONE);
            paramsAppHotkey.setVisibility(View.GONE);
            paramsHotkey.setVisibility(View.GONE);
            actionHint.setText("Кнопка с компьютера: можно изменить название, иконку и цвет. Действие и параметры заданы на ПК.");
        } else {
            paramsRun.setVisibility(spec.paramKind == ActionCatalog.KIND_RUN ? View.VISIBLE : View.GONE);
            paramsAppHotkey.setVisibility(spec.paramKind == ActionCatalog.KIND_APP_HOTKEY ? View.VISIBLE : View.GONE);
            boolean keys = spec.paramKind == ActionCatalog.KIND_HOTKEY || spec.paramKind == ActionCatalog.KIND_APP_HOTKEY;
            paramsHotkey.setVisibility(keys ? View.VISIBLE : View.GONE);
            actionHint.setText(spec.hint);
        }
        updateModChips();
        updatePreview();
    }

    private void updatePreview() {
        if (previewWrap == null) return;
        String label = etLabel.getText().toString().trim();
        if (label.length() == 0) label = "Кнопка";
        TileView t = new TileView(getContext(), false, selectedIcon, label, selectedColor);
        t.prepareAsPreview();
        boolean isVol = currentSpec != null && ActionCatalog.isVolumeAction(currentSpec.action);
        if (isVol) {
            t.setVolumeMode(true);
            t.setVolumeState(68, false, false);
        }
        int w = Ui.dp(getContext(), 112);
        int h = Math.round(w * 1.08f);
        if (isVol) w = w * 2 + Ui.dp(getContext(), 11);
        FrameLayout.LayoutParams lp = new FrameLayout.LayoutParams(w, h, Gravity.CENTER);
        previewWrap.removeAllViews();
        previewWrap.addView(t, lp);
    }

    private void save() {
        String label = etLabel.getText().toString().trim();
        if (label.length() == 0) {
            toast("Введите название кнопки");
            etLabel.requestFocus();
            return;
        }
        if (serverButton) {
            if (editing == null) return;
            DeckButton btn = new DeckButton();
            btn.id = editing.id;
            btn.label = label;
            btn.icon = selectedIcon;
            btn.color = selectedColor;
            btn.specId = editing.specId;
            btn.action = editing.action;
            btn.params = editing.params;
            listener.onSaved(btn);
            dismiss();
            return;
        }
        ActionCatalog.Spec spec = currentSpec;
        JSONObject params = new JSONObject();
        try {
            if (spec.paramKind == ActionCatalog.KIND_RUN) {
                String target = etTarget.getText().toString().trim();
                if (target.length() == 0) {
                    toast("Укажите программу, файл или ссылку");
                    etTarget.requestFocus();
                    return;
                }
                params.put("target", target);
                String window = etWindow.getText().toString().trim();
                if (window.length() > 0) params.put("window", window);
                if (editing != null) {
                    String args = editing.params.optString("args", "");
                    if (args.length() > 0) params.put("args", args);
                }
            } else if (spec.paramKind == ActionCatalog.KIND_HOTKEY || spec.paramKind == ActionCatalog.KIND_APP_HOTKEY) {
                if (spec.paramKind == ActionCatalog.KIND_APP_HOTKEY) {
                    String window = etAppWindow.getText().toString().trim();
                    if (window.length() == 0) {
                        toast("Укажите программу или окно");
                        etAppWindow.requestFocus();
                        return;
                    }
                    params.put("window", window);
                }
                List<String> selected = new ArrayList<>();
                for (int i = 0; i < MOD_NAMES.length; i++) {
                    if (mods[i]) selected.add(MOD_NAMES[i]);
                }
                params.put("mods", TextUtils.join(",", selected));
                params.put("key", ActionCatalog.keyNameAt(keyIdx));
            } else {
                Iterator<String> it = spec.params.keys();
                while (it.hasNext()) {
                    String k = it.next();
                    params.put(k, spec.params.opt(k));
                }
            }
        } catch (Exception e) {
            toast("Не удалось сохранить кнопку");
            return;
        }
        DeckButton btn = editing != null ? editing : new DeckButton();
        btn.label = label;
        btn.icon = selectedIcon;
        btn.color = selectedColor;
        btn.specId = spec.id;
        btn.action = spec.action;
        btn.params = params;
        listener.onSaved(btn);
        dismiss();
    }

    private void toast(String msg) {
        Toast.makeText(getContext(), msg, Toast.LENGTH_SHORT).show();
    }
}
