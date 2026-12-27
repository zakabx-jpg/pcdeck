package ru.pcdeck.app;

import android.app.Dialog;
import android.content.Context;
import android.graphics.Color;
import android.graphics.Rect;
import android.graphics.drawable.ColorDrawable;
import android.os.Build;
import android.os.Bundle;
import android.util.DisplayMetrics;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.view.ViewTreeObserver;
import android.view.Window;
import android.view.WindowInsets;
import android.view.WindowManager;
import android.view.WindowMetrics;

public abstract class SheetDialog extends Dialog {
    private final float heightFraction;
    private int baseHeight;

    public SheetDialog(Context c, float heightFraction) {
        super(c, R.style.SheetDialogTheme);
        this.heightFraction = heightFraction;
        Window w = getWindow();
        if (w != null) {
            w.requestFeature(Window.FEATURE_NO_TITLE);
            w.setBackgroundDrawable(new ColorDrawable(Color.TRANSPARENT));
            w.addFlags(WindowManager.LayoutParams.FLAG_DIM_BEHIND);
            WindowManager.LayoutParams lp = w.getAttributes();
            lp.width = WindowManager.LayoutParams.MATCH_PARENT;
            lp.height = WindowManager.LayoutParams.WRAP_CONTENT;
            lp.gravity = Gravity.BOTTOM;
            lp.dimAmount = 0.72f;
            w.setAttributes(lp);
            w.setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE);
        }
        setCanceledOnTouchOutside(true);
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
    }

    @Override
    public void setContentView(int layoutResID) {
        super.setContentView(layoutResID);
        View content = findViewById(android.R.id.content);
        if (content instanceof ViewGroup && ((ViewGroup) content).getChildCount() > 0) {
            ((ViewGroup) content).getChildAt(0).setBackground(Ui.sheetBg(getContext()));
        }
        View handle = findViewById(R.id.sheetHandle);
        if (handle != null) handle.setBackground(Ui.rounded(Ui.DIM, Ui.dp(getContext(), 2)));
    }

    protected void applyHeight() {
        Window w = getWindow();
        if (w == null) return;
        baseHeight = Math.round(availableHeight() * heightFraction);
        applyWindowHeight(baseHeight);
        final View decor = w.getDecorView();
        decor.getViewTreeObserver().addOnGlobalLayoutListener(new ViewTreeObserver.OnGlobalLayoutListener() {
            @Override
            public void onGlobalLayout() {
                updateWindowHeight(decor);
            }
        });
        decor.setOnApplyWindowInsetsListener(new View.OnApplyWindowInsetsListener() {
            @Override
            public WindowInsets onApplyWindowInsets(View v, WindowInsets insets) {
                v.post(new Runnable() {
                    @Override
                    public void run() {
                        updateWindowHeight(decor);
                    }
                });
                return v.onApplyWindowInsets(insets);
            }
        });
    }

    private void updateWindowHeight(View decor) {
        Rect r = new Rect();
        decor.getWindowVisibleDisplayFrame(r);
        int visibleH = r.height();
        int avail = availableHeight();
        int target = baseHeight;
        if (visibleH > 0 && visibleH < avail - Ui.dp(getContext(), 120)) {
            target = Math.min(baseHeight, Math.max(Ui.dp(getContext(), 280), visibleH - Ui.dp(getContext(), 8)));
        }
        applyWindowHeight(target);
    }

    private void applyWindowHeight(int h) {
        Window w = getWindow();
        if (w == null) return;
        WindowManager.LayoutParams lp = w.getAttributes();
        if (lp.height == h && lp.width == WindowManager.LayoutParams.MATCH_PARENT) return;
        lp.width = WindowManager.LayoutParams.MATCH_PARENT;
        lp.height = h;
        lp.gravity = Gravity.BOTTOM;
        lp.dimAmount = 0.72f;
        w.setAttributes(lp);
    }

    private int availableHeight() {
        if (Build.VERSION.SDK_INT >= 30) {
            try {
                WindowMetrics wm = getWindow().getWindowManager().getCurrentWindowMetrics();
                Rect r = wm.getBounds();
                WindowInsets wi = wm.getWindowInsets();
                android.graphics.Insets ins = wi.getInsets(WindowInsets.Type.systemBars() | WindowInsets.Type.displayCutout());
                return r.height() - ins.top - ins.bottom;
            } catch (Exception ignored) {
            }
        }
        DisplayMetrics dm = getContext().getResources().getDisplayMetrics();
        return dm.heightPixels - Ui.dp(getContext(), 64);
    }
}
