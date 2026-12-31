package ru.pcdeck.app;

import android.app.Dialog;
import android.content.Context;
import android.content.res.Configuration;
import android.graphics.Color;
import android.graphics.Rect;
import android.graphics.drawable.ColorDrawable;
import android.os.Build;
import android.os.Bundle;
import android.util.DisplayMetrics;
import android.view.Gravity;
import android.view.MotionEvent;
import android.view.VelocityTracker;
import android.view.View;
import android.view.ViewConfiguration;
import android.view.ViewGroup;
import android.view.ViewTreeObserver;
import android.view.Window;
import android.view.WindowInsets;
import android.view.WindowManager;
import android.view.WindowMetrics;
import android.view.animation.DecelerateInterpolator;

public abstract class SheetDialog extends Dialog {
    private final float heightFraction;
    private int baseHeight;
    private View sheetRoot;
    private boolean dismissing;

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
    protected void onStart() {
        super.onStart();
        dismissing = false;
        if (sheetRoot != null) {
            sheetRoot.animate().cancel();
            sheetRoot.setTranslationY(0f);
        }
    }

    @Override
    public void setContentView(int layoutResID) {
        super.setContentView(layoutResID);
        View content = findViewById(android.R.id.content);
        if (content instanceof ViewGroup && ((ViewGroup) content).getChildCount() > 0) {
            sheetRoot = ((ViewGroup) content).getChildAt(0);
            sheetRoot.setBackground(Ui.sheetBg(getContext()));
        }
        View handle = findViewById(R.id.sheetHandle);
        if (handle != null) {
            handle.setBackground(Ui.rounded(Ui.DIM, Ui.dp(getContext(), 2)));
        }
        View area = findViewById(R.id.sheetHandleArea);
        if (area != null && handle != null) {
            setupHandleDrag(area, handle);
        }
    }

    private void setupHandleDrag(final View area, final View bar) {
        final View root = sheetRoot;
        if (root == null) return;
        final Context ctx = getContext();
        final int touchSlop = ViewConfiguration.get(ctx).getScaledTouchSlop();
        final int flingThreshold = Ui.dp(ctx, 650);
        final int dismissMin = Ui.dp(ctx, 64);
        final int dismissMax = Ui.dp(ctx, 120);

        area.setClickable(true);
        area.setFocusable(true);
        area.setContentDescription("Закрыть");
        area.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                if (!dismissing && isShowing()) dismiss();
            }
        });
        area.setOnTouchListener(new View.OnTouchListener() {
            float startY;
            float startX;
            boolean active;
            boolean dragging;
            VelocityTracker tracker;

            @Override
            public boolean onTouch(View v, MotionEvent ev) {
                switch (ev.getActionMasked()) {
                    case MotionEvent.ACTION_DOWN:
                        if (dismissing) return true;
                        if (tracker != null) {
                            tracker.recycle();
                            tracker = null;
                        }
                        root.animate().cancel();
                        active = true;
                        dragging = false;
                        startY = ev.getRawY();
                        startX = ev.getRawX();
                        tracker = VelocityTracker.obtain();
                        tracker.addMovement(ev);
                        bar.animate().scaleX(1.3f).scaleY(1.3f).setDuration(90).start();
                        return true;
                    case MotionEvent.ACTION_MOVE:
                        if (!active) return true;
                        if (tracker != null) tracker.addMovement(ev);
                        float dy = ev.getRawY() - startY;
                        float dx = ev.getRawX() - startX;
                        if (!dragging && dy > touchSlop && dy > Math.abs(dx)) {
                            dragging = true;
                        }
                        if (dragging) {
                            root.setTranslationY(Math.max(0f, dy));
                        }
                        return true;
                    case MotionEvent.ACTION_UP:
                        if (!active) return true;
                        active = false;
                        bar.animate().scaleX(1f).scaleY(1f).setDuration(90).start();
                        float upDy = ev.getRawY() - startY;
                        float upDx = ev.getRawX() - startX;
                        float vy = 0f;
                        if (tracker != null) {
                            tracker.addMovement(ev);
                            tracker.computeCurrentVelocity(1000);
                            vy = tracker.getYVelocity();
                            tracker.recycle();
                            tracker = null;
                        }
                        boolean tap = !dragging && Math.abs(upDy) <= touchSlop && Math.abs(upDx) <= touchSlop;
                        if (dragging) {
                            int h = root.getHeight();
                            int threshold = Math.min(dismissMax, Math.max(dismissMin, Math.round(h * 0.18f)));
                            boolean fling = vy > flingThreshold && upDy > touchSlop;
                            if (upDy >= threshold || fling) {
                                dismissAnimated(root);
                            } else {
                                snapBack(root);
                            }
                        } else if (tap) {
                            v.performClick();
                        } else if (root.getTranslationY() != 0f) {
                            snapBack(root);
                        }
                        return true;
                    case MotionEvent.ACTION_CANCEL:
                        active = false;
                        if (tracker != null) {
                            tracker.recycle();
                            tracker = null;
                        }
                        bar.animate().scaleX(1f).scaleY(1f).setDuration(90).start();
                        if (root.getTranslationY() != 0f) snapBack(root);
                        return true;
                }
                return false;
            }
        });
    }

    private void dismissAnimated(final View root) {
        if (dismissing) return;
        dismissing = true;
        root.animate().cancel();
        root.animate()
                .translationY(root.getHeight() + Ui.dp(getContext(), 32))
                .setDuration(180)
                .setInterpolator(new DecelerateInterpolator())
                .withEndAction(new Runnable() {
                    @Override
                    public void run() {
                        if (isShowing()) dismiss();
                    }
                })
                .start();
    }

    private void snapBack(View root) {
        root.animate().cancel();
        root.animate()
                .translationY(0f)
                .setDuration(170)
                .setInterpolator(new DecelerateInterpolator())
                .start();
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

    protected int sheetWidth() {
        Context c = getContext();
        if (c.getResources().getConfiguration().orientation != Configuration.ORIENTATION_LANDSCAPE) {
            return WindowManager.LayoutParams.MATCH_PARENT;
        }
        DisplayMetrics dm = c.getResources().getDisplayMetrics();
        int maxW = Ui.dp(c, 620);
        if (dm.widthPixels <= maxW + Ui.dp(c, 32)) return WindowManager.LayoutParams.MATCH_PARENT;
        return maxW;
    }

    private void applyWindowHeight(int h) {
        Window w = getWindow();
        if (w == null) return;
        WindowManager.LayoutParams lp = w.getAttributes();
        int width = sheetWidth();
        int gravity = Gravity.BOTTOM | Gravity.CENTER_HORIZONTAL;
        if (lp.height == h && lp.width == width && lp.gravity == gravity) return;
        lp.width = width;
        lp.height = h;
        lp.gravity = gravity;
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
