package ru.pcdeck.app;

import android.animation.ValueAnimator;
import android.content.Context;
import android.content.res.ColorStateList;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.ColorFilter;
import android.graphics.LinearGradient;
import android.graphics.Matrix;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.PixelFormat;
import android.graphics.RadialGradient;
import android.graphics.Rect;
import android.graphics.Shader;
import android.graphics.Typeface;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.RippleDrawable;
import android.os.SystemClock;
import android.text.TextUtils;
import android.view.Gravity;
import android.view.HapticFeedbackConstants;
import android.view.MotionEvent;
import android.view.View;
import android.view.ViewParent;
import android.view.animation.DecelerateInterpolator;
import android.view.animation.LinearInterpolator;
import android.view.animation.OvershootInterpolator;
import android.view.animation.PathInterpolator;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.TextView;

public class TileView extends FrameLayout {
    public interface VolumeListener {
        boolean onVolumeSwipeStart(TileView tile);
        void onVolumeSwipeMove(TileView tile, int level);
        void onVolumeSwipeEnd(TileView tile, int level);
        void onVolumeSwipeOffline(TileView tile);
    }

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
    private String baseIcon = "⚡";
    private static final int TILE_RIPPLE_COLOR = 0x30FFFFFF;
    private static final int VOL_WAVE_ROWS_MAX = 64;
    private static final float VOL_BODY_DENSE = 0.94f;
    private static final float[] VOL_SCALES = { 0.5f, 0.9f, 1.15f, 0.72f, 0.42f };
    private static final float[] VOL_ALPHAS = { 0.28f, 0.72f, 1.0f, 0.58f, 0.24f };

    private boolean previewMode = false;
    // 0 = normal, 1 = compact, 2 = tight (landscape tiles narrower than 84dp)
    private int compact = 0;
    private int compactWidthPx = 0;
    private ValueAnimator touchWaveAnim;
    private float touchWaveT = -1f;
    private float touchWaveX = 0f;
    private float touchWaveY = 0f;

    private boolean volumeMode = false;
    private VolumeListener volumeListener;
    private int volumeLevel = 50;
    private boolean volumeMuted = false;
    private float volumeShown = 50f;
    private ValueAnimator volumeAnim;
    private boolean volumeAdjusting = false;
    private int volumeDir = 0;
    private float glowOpacity = 0f;
    private ValueAnimator glowAnim;
    private boolean settling = false;
    private float fillAlpha = 1f;
    private float fillSat = 1f;
    private ValueAnimator fillMixAnim;
    private ValueAnimator ringAnim;
    private float ringT = -1f;
    private float wavePhase = 0f;
    private int lastWaveFrame = -1;
    private long lastWaveTick = 0L;
    private boolean waveLoopRunning = false;
    private boolean windowVisible = true;

    private boolean tracking = false;
    private boolean swipeActive = false;
    private boolean swipeOnline = false;
    private boolean suppressClick = false;
    private boolean longFired = false;
    private int activePointer = -1;
    private float downX = 0f;
    private float downY = 0f;
    private float swipeStartLevel = 50f;
    private int swipeLevel = 50;
    private int swipeDir = 0;
    private float swipeRange = 1f;

    private final Paint bgPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint tintPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint dotPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint borderPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint miniPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint volumePaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint volumeArrowPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint volumeTextPaint = new Paint(Paint.ANTI_ALIAS_FLAG | Paint.SUBPIXEL_TEXT_FLAG);
    private final Paint volumeUnitPaint = new Paint(Paint.ANTI_ALIAS_FLAG | Paint.SUBPIXEL_TEXT_FLAG);
    private final Paint touchWavePaint = new Paint();
    private final Path clipPath = new Path();
    private final Path borderPath = new Path();
    private final Path arrowPath = new Path();
    private final Path arrowGlowPath = new Path();

    private final Runnable longPressRunnable = new Runnable() {
        @Override
        public void run() {
            if (!tracking || swipeActive || longFired || editing || !volumeMode) return;
            tracking = false;
            longFired = true;
            suppressClick = true;
            setPressed(false);
            performHapticFeedback(HapticFeedbackConstants.LONG_PRESS);
            performLongClick();
        }
    };

    private final Runnable settleRunnable = new Runnable() {
        @Override
        public void run() {
            if (!volumeAdjusting) {
                settling = false;
                animateGlowTo(0f, 240L);
            }
        }
    };

    private final Runnable waveTick = new Runnable() {
        @Override
        public void run() {
            if (!waveLoopRunning) return;
            if (!shouldAnimateWave()) {
                waveLoopRunning = false;
                return;
            }
            long now = SystemClock.uptimeMillis();
            long dt = Math.max(0L, now - lastWaveTick);
            lastWaveTick = now;
            float dur = waveDurationMs();
            if (dur > 0f) wavePhase = (wavePhase + dt / dur) % 1f;
            int frame = (int) Math.floor(wavePhase * 30f) % 30;
            if (frame != lastWaveFrame) {
                lastWaveFrame = frame;
                invalidate();
            }
            postOnAnimation(this);
        }
    };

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
        setForeground(new RippleDrawable(ColorStateList.valueOf(TILE_RIPPLE_COLOR), null, new TileRippleMask(radius)));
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
        blp.rightMargin = -Ui.dp(c, 4);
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

    public boolean isVolumeMode() {
        return volumeMode;
    }

    public boolean isWideTile() {
        return volumeMode;
    }

    public void setVolumeListener(VolumeListener l) {
        volumeListener = l;
    }

    public void setVolumeMode(boolean on) {
        if (volumeMode == on) return;
        volumeMode = on;
        if (addMode || iconView == null) return;
        if (on) {
            labelView.setMaxLines(1);
            labelView.setEllipsize(TextUtils.TruncateAt.END);
            updateVolumeIcon();
        } else {
            labelView.setMaxLines(2);
            iconView.setIcon(baseIcon);
        }
        applyIconSize();
        applyLabelStyle();
        updateWaveLoop();
        invalidate();
    }

    public void setCompact(int level, int widthPx) {
        if (compact == level && compactWidthPx == widthPx) return;
        compact = level;
        compactWidthPx = widthPx;
        if (addMode || labelView == null) return;
        boolean on = compact > 0;
        Context c = getContext();
        int padH = Ui.dp(c, on ? 8 : 12);
        setPadding(padH, Ui.dp(c, on ? 9 : 12), padH, Ui.dp(c, on ? 8 : 11));
        applyIconSize();
        applyLabelStyle();
    }

    private void applyIconSize() {
        if (iconView == null) return;
        LayoutParams ilp = (LayoutParams) iconView.getLayoutParams();
        boolean on = compact > 0;
        int dp = volumeMode ? (on ? 21 : 25) : (on ? 23 : 27);
        int is = Ui.dp(getContext(), dp);
        if (ilp.width != is || ilp.height != is) {
            ilp.width = is;
            ilp.height = is;
            iconView.setLayoutParams(ilp);
        }
    }

    private void applyLabelStyle() {
        if (labelView == null) return;
        boolean on = compact > 0;
        boolean tight = compact > 1;
        float size = !on ? 11f : (tight ? 8.8f : 9.5f);
        if (on) {
            labelView.setLetterSpacing(tight ? 0f : 0.005f);
        } else {
            labelView.setLetterSpacing(Ui.SHAPE == Ui.SHAPE_CHAMFER || Ui.SHAPE == Ui.SHAPE_OCT ? 0.04f : 0.015f);
        }
        int rightPad = 0;
        if (volumeMode) {
            rightPad = on ? 10 : ("crimson".equals(Ui.themeId()) ? 12 : 16);
            labelView.setPadding(0, 0, Ui.dp(getContext(), rightPad), 0);
        } else {
            labelView.setPadding(0, 0, 0, 0);
        }
        if (tight && compactWidthPx > 0) {
            CharSequence text = labelView.getText();
            int avail = compactWidthPx - Ui.dp(getContext(), 16) - Ui.dp(getContext(), rightPad);
            if (text != null && text.length() > 0 && avail > 0) {
                labelView.setTextSize(size);
                while (size > 7.2f && labelView.getPaint().measureText(text.toString()) > avail) {
                    size -= 0.2f;
                    labelView.setTextSize(size);
                }
            }
        }
        labelView.setTextSize(size);
    }

    public void setVolumeState(int level, boolean muted, boolean animate) {
        level = clampLevel(level);
        boolean changed = (level != volumeLevel) || (muted != volumeMuted);
        volumeLevel = level;
        volumeMuted = muted;
        if (volumeMode && iconView != null) updateVolumeIcon();

        float target = level;
        if (volumeAdjusting || !animate || previewMode || !isAttachedToWindow()) {
            cancelVolumeAnim();
            volumeShown = target;
        } else if (Math.abs(volumeShown - target) > 0.01f) {
            startVolumeAnim(target);
        } else {
            volumeShown = target;
        }

        float alphaTarget = muted ? 0.34f : 1f;
        float satTarget = muted ? 0.35f : 1f;
        if (!animate || previewMode || !isAttachedToWindow()) {
            cancelFillMixAnim();
            fillAlpha = alphaTarget;
            fillSat = satTarget;
        } else if (Math.abs(fillAlpha - alphaTarget) > 0.001f || Math.abs(fillSat - satTarget) > 0.001f) {
            startFillMixAnim(alphaTarget, satTarget);
        }
        updateWaveLoop();
        if (changed || volumeMode) invalidate();
    }

    public void startVolumeFx() {
        if (!volumeMode || previewMode) return;
        startRingFx();
        settling = true;
        removeCallbacks(settleRunnable);
        animateGlowTo(0.6f, 240L);
        postDelayed(settleRunnable, 560);
        invalidate();
    }

    public void bind(String icon, String label) {
        if (addMode) return;
        baseIcon = icon != null && icon.length() > 0 ? icon : "⚡";
        iconView.setIcon(baseIcon);
        labelView.setText(label != null && label.length() > 0 ? label : "Кнопка");
        if (volumeMode) updateVolumeIcon();
    }

    public void setEditBadge(boolean show) {
        editBadge = show;
        if (badgeView != null) badgeView.setVisibility(show ? VISIBLE : GONE);
    }

    public void setEditing(boolean on) {
        if (editing == on) return;
        editing = on;
        if (editing && volumeMode) {
            removeCallbacks(longPressRunnable);
            tracking = false;
            swipeActive = false;
            swipeOnline = false;
            longFired = false;
            setParentTouchBlock(false);
            if (volumeAdjusting) {
                volumeAdjusting = false;
                volumeDir = 0;
                animate().cancel();
                setScaleX(1f);
                setScaleY(1f);
                animateGlowTo(0f, 180L);
            }
            setPressed(false);
        }
        updateWaveLoop();
        invalidate();
    }

    public void prepareAsPreview() {
        setClickable(false);
        setFocusable(false);
        setForeground(null);
        previewMode = true;
        invalidate();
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

    public static String volumeIconFor(String baseIcon, int level, boolean muted) {
        String raw = PixelIcons.normalize(baseIcon);
        boolean speaker = "🔊".equals(raw) || "🔉".equals(raw) || "🔇".equals(raw);
        if (!speaker) return baseIcon != null && baseIcon.length() > 0 ? baseIcon : "🔊";
        if (muted || level <= 0) return "🔇";
        if (level <= 50) return "🔉";
        return "🔊";
    }

    private static int clampLevel(int v) {
        if (v < 0) return 0;
        if (v > 100) return 100;
        return v;
    }

    private void updateVolumeIcon() {
        if (!volumeMode || iconView == null) return;
        String ic = volumeIconFor(baseIcon, volumeLevel, volumeMuted);
        if (!ic.equals(iconView.getIcon())) iconView.setIcon(ic);
        String label = labelView != null ? labelView.getText().toString().trim() : "";
        if (label.isEmpty()) label = "Громкость";
        setContentDescription(label + ": " + (volumeMuted ? "без звука" : volumeLevel + "%"));
    }

    private void cancelVolumeAnim() {
        if (volumeAnim != null) {
            volumeAnim.cancel();
            volumeAnim = null;
        }
    }

    private void startVolumeAnim(float target) {
        cancelVolumeAnim();
        volumeAnim = ValueAnimator.ofFloat(volumeShown, target);
        volumeAnim.setDuration(260);
        volumeAnim.setInterpolator(new PathInterpolator(0.22f, 0.9f, 0.3f, 1f));
        volumeAnim.addUpdateListener(new ValueAnimator.AnimatorUpdateListener() {
            @Override
            public void onAnimationUpdate(ValueAnimator a) {
                volumeShown = (Float) a.getAnimatedValue();
                invalidate();
            }
        });
        volumeAnim.start();
    }

    private void cancelFillMixAnim() {
        if (fillMixAnim != null) {
            fillMixAnim.cancel();
            fillMixAnim = null;
        }
    }

    private void startFillMixAnim(float alphaTarget, float satTarget) {
        cancelFillMixAnim();
        final float a0 = fillAlpha;
        final float s0 = fillSat;
        final float a1 = alphaTarget;
        final float s1 = satTarget;
        fillMixAnim = ValueAnimator.ofFloat(0f, 1f);
        fillMixAnim.setDuration(170);
        fillMixAnim.setInterpolator(new DecelerateInterpolator());
        fillMixAnim.addUpdateListener(new ValueAnimator.AnimatorUpdateListener() {
            @Override
            public void onAnimationUpdate(ValueAnimator a) {
                float t = (Float) a.getAnimatedValue();
                fillAlpha = a0 + (a1 - a0) * t;
                fillSat = s0 + (s1 - s0) * t;
                invalidate();
            }
        });
        fillMixAnim.start();
    }

    private void animateGlowTo(float target, long duration) {
        if (glowAnim != null) {
            glowAnim.cancel();
            glowAnim = null;
        }
        if (Math.abs(glowOpacity - target) < 0.001f) {
            glowOpacity = target;
            invalidate();
            return;
        }
        if (!isAttachedToWindow() || duration <= 0L) {
            glowOpacity = target;
            invalidate();
            return;
        }
        glowAnim = ValueAnimator.ofFloat(glowOpacity, target);
        glowAnim.setDuration(duration);
        glowAnim.setInterpolator(new DecelerateInterpolator());
        glowAnim.addUpdateListener(new ValueAnimator.AnimatorUpdateListener() {
            @Override
            public void onAnimationUpdate(ValueAnimator a) {
                glowOpacity = (Float) a.getAnimatedValue();
                invalidate();
            }
        });
        glowAnim.start();
    }

    private void startRingFx() {
        if (ringAnim != null) {
            ringAnim.cancel();
            ringAnim = null;
        }
        ringT = 0f;
        if (!isAttachedToWindow()) {
            ringT = -1f;
            return;
        }
        ringAnim = ValueAnimator.ofFloat(0f, 1f);
        ringAnim.setDuration(550);
        ringAnim.setInterpolator(new DecelerateInterpolator(1.5f));
        ringAnim.addUpdateListener(new ValueAnimator.AnimatorUpdateListener() {
            @Override
            public void onAnimationUpdate(ValueAnimator a) {
                ringT = (Float) a.getAnimatedValue();
                invalidate();
            }
        });
        ringAnim.start();
    }

    private void startTouchWave(float x, float y) {
        if (addMode || previewMode || !isAttachedToWindow()) return;
        touchWaveX = x;
        touchWaveY = y;
        if (touchWaveAnim != null) {
            touchWaveAnim.cancel();
            touchWaveAnim = null;
        }
        touchWaveT = 0f;
        touchWaveAnim = ValueAnimator.ofFloat(0f, 1f);
        touchWaveAnim.setDuration(560L);
        touchWaveAnim.setInterpolator(new LinearInterpolator());
        touchWaveAnim.addUpdateListener(new ValueAnimator.AnimatorUpdateListener() {
            @Override
            public void onAnimationUpdate(ValueAnimator a) {
                touchWaveT = (Float) a.getAnimatedValue();
                invalidate();
            }
        });
        touchWaveAnim.start();
        invalidate();
    }

    private void cancelTouchWave() {
        if (touchWaveAnim != null) {
            touchWaveAnim.cancel();
            touchWaveAnim = null;
        }
        touchWaveT = -1f;
    }

    private static float waveRadiusPx(float tt, float maxR) {
        if (tt <= 0f) return 0f;
        float u = Math.min(1f, tt / 0.9f);
        return maxR * (1f - (1f - u) * (1f - u));
    }

    private static float ringStrength(float dist, float radius, float pitch) {
        if (radius <= 0f) return 0f;
        float delta = dist - radius;
        float lead = 0.9f * pitch;
        float trail = 3.2f * pitch;
        if (delta >= 0f) {
            if (delta >= lead) return 0f;
            return 1f - delta / lead;
        }
        float u = -delta / trail;
        if (u >= 1f) return 0f;
        return (1f - u) * (1f - u * 0.35f);
    }

    private static int mixWhite(int color, float t) {
        int r = Color.red(color);
        int g = Color.green(color);
        int b = Color.blue(color);
        r = r + Math.round((255 - r) * t);
        g = g + Math.round((255 - g) * t);
        b = b + Math.round((255 - b) * t);
        return Color.rgb(Math.min(255, r), Math.min(255, g), Math.min(255, b));
    }

    private void drawTouchWave(Canvas canvas, float w, float h, float d) {
        float t = touchWaveT;
        if (t < 0f || t >= 1f) return;
        float pitch = 5f * d;
        int cols = (int) Math.ceil(w / pitch);
        int rows = (int) Math.ceil(h / pitch);
        if (cols <= 0 || rows <= 0) return;
        float dxMax = Math.max(touchWaveX, w - touchWaveX);
        float dyMax = Math.max(touchWaveY, h - touchWaveY);
        float maxR = (float) Math.hypot(dxMax, dyMax);
        if (maxR < 1f) return;
        float fade = t < 0.66f ? 1f : 1f - (t - 0.66f) / 0.34f;
        if (fade <= 0f) return;
        float r1 = waveRadiusPx(t, maxR);
        float t2 = (t - 0.16f) / 0.84f;
        float r2 = t2 > 0f ? waveRadiusPx(t2, maxR) : 0f;
        int waveColor = mixWhite(tileColor, 0.52f);
        boolean glow = Ui.SHAPE == Ui.SHAPE_TUBE;
        touchWavePaint.setShader(null);
        touchWavePaint.setStyle(Paint.Style.FILL);
        touchWavePaint.setAntiAlias(false);
        for (int row = 0; row < rows; row++) {
            float cy = (row + 0.5f) * pitch;
            for (int col = 0; col < cols; col++) {
                float cx = (col + 0.5f) * pitch;
                float dist = (float) Math.hypot(cx - touchWaveX, cy - touchWaveY);
                float s = ringStrength(dist, r1, pitch);
                if (r2 > 0f) {
                    float s2 = ringStrength(dist, r2, pitch) * 0.5f;
                    if (s2 > s) s = s2;
                }
                float weight = clamp01(s * fade);
                if (weight < 0.08f) continue;
                if (volHash(col, row) > weight) continue;
                float h2 = volHash(col + 17, row + 31);
                int base;
                if (weight > 0.82f) base = h2 > 0.42f ? 4 : 3;
                else if (weight > 0.55f) base = h2 > 0.55f ? 3 : 2;
                else if (weight > 0.32f) base = h2 > 0.58f ? 2 : 1;
                else continue;
                int size = Math.max(1, Math.round(base * d));
                float left = Math.round(cx - size / 2f);
                float top = Math.round(cy - size / 2f);
                float alpha = 0.78f * weight;
                if (glow) {
                    int gs = size + Math.max(2, Math.round(3f * d));
                    touchWavePaint.setColor(withAlpha(waveColor, alpha * 0.22f));
                    float gl = Math.round(cx - gs / 2f);
                    float gt = Math.round(cy - gs / 2f);
                    canvas.drawRect(gl, gt, gl + gs, gt + gs, touchWavePaint);
                }
                touchWavePaint.setColor(withAlpha(waveColor, alpha));
                canvas.drawRect(left, top, left + size, top + size, touchWavePaint);
            }
        }
        touchWavePaint.setAntiAlias(true);
    }

    private void setVolumeAdjusting(boolean adjusting, int dir) {
        volumeAdjusting = adjusting;
        volumeDir = adjusting ? dir : 0;
        if (adjusting) {
            settling = false;
            removeCallbacks(settleRunnable);
            animate().cancel();
            animate().scaleX(1.02f).scaleY(1.02f).setDuration(120).start();
            animateGlowTo("violet".equals(Ui.themeId()) ? 1f : 0.95f, 240L);
        } else {
            animate().cancel();
            animate().scaleX(1f).scaleY(1f).setDuration(140).start();
            animateGlowTo(0f, 200L);
        }
        updateWaveLoop();
        invalidate();
    }

    private boolean isWaveShape() {
        return Ui.SHAPE != Ui.SHAPE_CHAMFER && Ui.SHAPE != Ui.SHAPE_OCT;
    }

    private boolean shouldAnimateWave() {
        return volumeMode && !editing && isWaveShape() && volumeLevel > 0 && !volumeMuted
                && windowVisible && isAttachedToWindow() && isShown();
    }

    private float waveDurationMs() {
        if (previewMode) return 4200f;
        if (Ui.SHAPE == Ui.SHAPE_PILL) return 4800f;
        if (volumeAdjusting) return 1800f;
        return 3600f;
    }

    private void updateWaveLoop() {
        boolean need = shouldAnimateWave();
        if (need) {
            if (!waveLoopRunning) {
                waveLoopRunning = true;
                lastWaveFrame = -1;
                lastWaveTick = SystemClock.uptimeMillis();
                postOnAnimation(waveTick);
            }
        } else {
            waveLoopRunning = false;
            lastWaveFrame = -1;
            removeCallbacks(waveTick);
        }
    }

    @Override
    protected void onAttachedToWindow() {
        super.onAttachedToWindow();
        updateWaveLoop();
    }

    @Override
    protected void onDetachedFromWindow() {
        waveLoopRunning = false;
        removeCallbacks(waveTick);
        removeCallbacks(longPressRunnable);
        removeCallbacks(settleRunnable);
        cancelVolumeAnim();
        cancelFillMixAnim();
        cancelTouchWave();
        if (glowAnim != null) {
            glowAnim.cancel();
            glowAnim = null;
        }
        if (ringAnim != null) {
            ringAnim.cancel();
            ringAnim = null;
        }
        ringT = -1f;
        tracking = false;
        swipeActive = false;
        activePointer = -1;
        setParentTouchBlock(false);
        super.onDetachedFromWindow();
    }

    @Override
    public void onWindowVisibilityChanged(int visibility) {
        super.onWindowVisibilityChanged(visibility);
        windowVisible = (visibility == VISIBLE);
        updateWaveLoop();
    }

    @Override
    protected void onVisibilityChanged(View changedView, int visibility) {
        super.onVisibilityChanged(changedView, visibility);
        updateWaveLoop();
    }

    private void setParentTouchBlock(boolean blocked) {
        ViewParent p = getParent();
        if (p != null) p.requestDisallowInterceptTouchEvent(blocked);
    }

    @Override
    public boolean onTouchEvent(MotionEvent ev) {
        if (ev.getActionMasked() == MotionEvent.ACTION_DOWN) {
            startTouchWave(ev.getX(), ev.getY());
        }
        if (addMode || !volumeMode || editing) return super.onTouchEvent(ev);
        float d = density;
        float th = 7f * d;
        int action = ev.getActionMasked();
        if (action == MotionEvent.ACTION_DOWN) {
            activePointer = ev.getPointerId(0);
            downX = ev.getX();
            downY = ev.getY();
            tracking = true;
            longFired = false;
            swipeActive = false;
            swipeOnline = false;
            suppressClick = false;
            setParentTouchBlock(true);
            setPressed(true);
            drawableHotspotChanged(downX, downY);
            removeCallbacks(longPressRunnable);
            postDelayed(longPressRunnable, 420);
            return true;
        }
        if (action == MotionEvent.ACTION_CANCEL) {
            removeCallbacks(longPressRunnable);
            if (swipeActive) {
                boolean wasOnline = swipeOnline;
                swipeActive = false;
                swipeOnline = false;
                if (wasOnline) finishOnlineSwipe();
            }
            tracking = false;
            suppressClick = true;
            activePointer = -1;
            setParentTouchBlock(false);
            setPressed(false);
            return true;
        }
        if (action != MotionEvent.ACTION_MOVE && action != MotionEvent.ACTION_UP
                && action != MotionEvent.ACTION_POINTER_DOWN && action != MotionEvent.ACTION_POINTER_UP) {
            return true;
        }
        if (activePointer == -1) return true;
        if (action == MotionEvent.ACTION_POINTER_DOWN) return true;
        if (action == MotionEvent.ACTION_POINTER_UP) {
            int upId = ev.getPointerId(ev.getActionIndex());
            if (upId == activePointer) {
                // active pointer lifted while another is down; finish gracefully
                removeCallbacks(longPressRunnable);
                if (swipeActive) {
                    boolean wasOnline = swipeOnline;
                    swipeActive = false;
                    swipeOnline = false;
                    if (wasOnline) finishOnlineSwipe();
                }
                tracking = false;
                suppressClick = true;
                activePointer = -1;
                setParentTouchBlock(false);
                setPressed(false);
            }
            return true;
        }
        int idx = ev.findPointerIndex(activePointer);
        if (idx < 0) {
            if (action == MotionEvent.ACTION_UP) {
                tracking = false;
                swipeActive = false;
                activePointer = -1;
                setParentTouchBlock(false);
                setPressed(false);
            }
            return true;
        }
        float x = ev.getX(idx);
        float y = ev.getY(idx);
        if (action == MotionEvent.ACTION_MOVE) {
            if (swipeActive) {
                if (swipeOnline) {
                    float dx = x - downX;
                    updateSwipeDir(dx);
                    int lv = clampLevel(Math.round(swipeStartLevel + (dx / swipeRange) * 100f));
                    if (lv != swipeLevel) {
                        swipeLevel = lv;
                        if (volumeListener != null) volumeListener.onVolumeSwipeMove(this, lv);
                    }
                }
                return true;
            }
            if (!tracking) return true;
            float dx = x - downX;
            float dy = y - downY;
            if (Math.abs(dx) > th && Math.abs(dx) > Math.abs(dy) * 1.15f) {
                removeCallbacks(longPressRunnable);
                tracking = false;
                boolean online = volumeListener != null && volumeListener.onVolumeSwipeStart(this);
                swipeActive = true;
                swipeOnline = online;
                swipeStartLevel = volumeLevel;
                swipeLevel = volumeLevel;
                swipeDir = dx > 0f ? 1 : (dx < 0f ? -1 : 0);
                swipeRange = Math.max(getWidth() * 1.15f, 130f * d);
                suppressClick = true;
                setParentTouchBlock(true);
                setPressed(false);
                if (online) {
                    setVolumeAdjusting(true, swipeDir);
                    performHapticFeedback(HapticFeedbackConstants.CLOCK_TICK);
                    int lv = clampLevel(Math.round(swipeStartLevel + (dx / swipeRange) * 100f));
                    if (lv != swipeLevel) {
                        swipeLevel = lv;
                        volumeListener.onVolumeSwipeMove(this, lv);
                    }
                } else {
                    if (volumeListener != null) volumeListener.onVolumeSwipeOffline(this);
                }
                return true;
            }
            if (Math.abs(dy) > th && Math.abs(dy) > Math.abs(dx)) {
                removeCallbacks(longPressRunnable);
                tracking = false;
                suppressClick = true;
                setParentTouchBlock(false);
                setPressed(false);
                return true;
            }
            return true;
        }
        // ACTION_UP
        removeCallbacks(longPressRunnable);
        activePointer = -1;
        setParentTouchBlock(false);
        setPressed(false);
        if (swipeActive) {
            boolean wasOnline = swipeOnline;
            swipeActive = false;
            swipeOnline = false;
            tracking = false;
            suppressClick = true;
            if (wasOnline) finishOnlineSwipe();
            return true;
        }
        boolean click = tracking && !longFired && !suppressClick;
        tracking = false;
        if (click) performClick();
        return true;
    }

    private void updateSwipeDir(float dx) {
        int dir = dx > 0f ? 1 : (dx < 0f ? -1 : 0);
        if (dir != swipeDir) {
            swipeDir = dir;
            volumeDir = dir;
            invalidate();
        }
    }

    private void finishOnlineSwipe() {
        setVolumeAdjusting(false, 0);
        if (volumeListener != null) volumeListener.onVolumeSwipeEnd(this, swipeLevel);
        startVolumeFx();
        performHapticFeedback(HapticFeedbackConstants.CLOCK_TICK);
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
        if (volumeMode) drawVolume(canvas, w, h);
        drawTouchWave(canvas, w, h, density);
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

    private static float clamp01(float v) {
        if (v < 0f) return 0f;
        if (v > 1f) return 1f;
        return v;
    }

    private static int withAlpha(int color, float alpha) {
        float a = clamp01(alpha) * (Color.alpha(color) / 255f);
        return (color & 0x00FFFFFF) | (Math.round(a * 255f) << 24);
    }

    private static int desaturate(int color, float sat) {
        if (sat >= 0.999f) return color;
        if (sat < 0f) sat = 0f;
        int r = Color.red(color);
        int g = Color.green(color);
        int b = Color.blue(color);
        float gray = 0.299f * r + 0.587f * g + 0.114f * b;
        int nr = Math.min(255, Math.max(0, Math.round(gray + (r - gray) * sat)));
        int ng = Math.min(255, Math.max(0, Math.round(gray + (g - gray) * sat)));
        int nb = Math.min(255, Math.max(0, Math.round(gray + (b - gray) * sat)));
        return Color.argb(Color.alpha(color), nr, ng, nb);
    }

    private void drawVolume(Canvas canvas, float w, float h) {
        float d = density;
        float shown = clamp01(volumeShown / 100f);
        float fillOpacity = editing ? 0.34f : fillAlpha;
        int col = desaturate(tileColor, editing ? 1f : fillSat);
        float fillW = w * shown;

        if (shown > 0.0005f && fillOpacity > 0.001f) {
            if (Ui.SHAPE == Ui.SHAPE_CHAMFER || Ui.SHAPE == Ui.SHAPE_OCT) {
                drawHudFill(canvas, w, h, fillW, col, fillOpacity, d);
            } else {
                drawWaveFill(canvas, w, h, fillW, col, fillOpacity, d);
            }
        }
        if (!editing) {
            if (glowOpacity > 0.001f) drawGlow(canvas, w, h, d);
            if (ringT >= 0f && ringT < 1f) drawRing(canvas, w, h, d);
            drawReadout(canvas, w, h, d);
            drawArrows(canvas, w, h, d);
        }
    }

    private static float volHash(int c, int r) {
        int n = (c + 1) * 374761393 + (r + 1) * 668265263;
        n = (n ^ (n >>> 13)) * 1274126177;
        n = n ^ (n >>> 16);
        return (n >>> 1) / 2147483647f;
    }

    private static float volDensity(float t) {
        if (t >= 2.5f) return VOL_BODY_DENSE;
        if (t >= 1.5f) return VOL_BODY_DENSE + (2.5f - t) * 0.06f;
        if (t >= 0.5f) return 1f - (1.5f - t) * 0.14f;
        if (t >= -0.5f) return 0.86f - (0.5f - t) * 0.34f;
        if (t >= -1.5f) return 0.52f - (-0.5f - t) * 0.24f;
        if (t >= -1.75f) return 0.28f * (t + 1.75f) / 0.25f;
        return 0f;
    }

    private void drawWaveFill(Canvas canvas, float w, float h, float fillW, int col, float opacity, float d) {
        int shape = Ui.SHAPE;
        float waveA;
        float leftF;
        float edgeF;
        if (shape == Ui.SHAPE_PILL) {
            waveA = 0.56f;
            leftF = 0.27f / 0.56f;
            edgeF = 1f;
        } else if (shape == Ui.SHAPE_TUBE) {
            waveA = 0.74f;
            leftF = 0.08f / 0.74f;
            edgeF = 0.46f / 0.74f;
        } else {
            waveA = 0.58f;
            leftF = 0.12f / 0.58f;
            edgeF = 1f;
        }
        float pitch = 5f * d;
        int rows = Math.min(VOL_WAVE_ROWS_MAX, Math.max(10, Math.round(h / pitch)));
        float stepY = h / rows;
        int frame = (int) Math.floor(wavePhase * 30f) % 30;
        int maxSize = Math.max(1, Math.round(4f * d));
        boolean full = volumeLevel >= 100;
        int fullCols = 0;
        int fullEdgeC = -1;
        if (full) {
            fullCols = (int) Math.floor(fillW / pitch + 0.5f);
            float gap = fullCols > 0 ? fillW - (fullCols - 0.5f) * pitch : fillW;
            if (fillW > 0.5f * d && (fullCols == 0 || gap > 1.25f * d)) {
                fullEdgeC = (int) Math.ceil(fillW / pitch);
            }
        }
        int maxCols = (int) Math.floor(fillW / pitch + 1.25f) + 1;
        volumePaint.setShader(null);
        volumePaint.setStyle(Paint.Style.FILL);
        volumePaint.setAntiAlias(false);
        for (int r = 0; r < rows; r++) {
            float cy = (r + 0.5f) * stepY;
            int count = full ? fullCols + (fullEdgeC >= 0 ? 1 : 0) : maxCols;
            for (int i = 0; i < count; i++) {
                int c;
                float cx;
                float weight;
                if (full) {
                    if (i < fullCols) {
                        c = i;
                        cx = (i + 0.5f) * pitch;
                    } else {
                        c = fullEdgeC;
                        cx = fillW - 0.5f * d;
                    }
                    weight = VOL_BODY_DENSE;
                } else {
                    c = i;
                    cx = (i + 0.5f) * pitch;
                    weight = volDensity((fillW - cx) / pitch);
                    if (weight <= 0f) continue;
                }
                if (volHash(c, r) > weight) continue;
                float h2 = volHash(c + 17, r + 31);
                int base = 2;
                if (weight > 0.82f) base = h2 > 0.42f ? 4 : 3;
                else if (weight > 0.55f) base = h2 > 0.55f ? 3 : 2;
                int noise = (int) (volHash(c + 7, r + 13) * 4f);
                int k = (r + c * 2 + noise) % 30;
                int local = (frame + k) % 30;
                int ki = local / 6;
                int size = Math.round(base * d * VOL_SCALES[ki]);
                if (size < 1) size = 1;
                else if (size > maxSize) size = maxSize;
                float factor = 1f;
                if (cx <= fillW && fillW > 0.001f) {
                    float gx = cx / fillW;
                    if (gx < 0f) gx = 0f;
                    else if (gx > 1f) gx = 1f;
                    factor = leftF + (edgeF - leftF) * gx;
                }
                float left = Math.round(cx - size / 2f);
                float top = Math.round(cy - size / 2f);
                volumePaint.setColor(withAlpha(col, waveA * factor * VOL_ALPHAS[ki] * opacity));
                canvas.drawRect(left, top, left + size, top + size, volumePaint);
            }
        }
        volumePaint.setAntiAlias(true);
    }

    private void drawHudFill(Canvas canvas, float w, float h, float fillW, int col, float opacity, float d) {
        volumePaint.setShader(null);
        volumePaint.setStyle(Paint.Style.FILL);
        if (Ui.SHAPE == Ui.SHAPE_CHAMFER) {
            volumePaint.setColor(withAlpha(col, 0.17f * opacity));
            canvas.drawRect(0f, 0f, fillW, h, volumePaint);
            volumePaint.setColor(withAlpha(col, 0.62f * opacity));
            float stripe = 5f * d;
            float thick = 2f * d;
            for (float x = 0f; x < fillW; x += stripe) {
                canvas.drawRect(x, 0f, Math.min(fillW, x + thick), h, volumePaint);
            }
            volumePaint.setColor(withAlpha(col, 0.92f * opacity));
            canvas.drawRect(Math.max(0f, fillW - 2f * d), 0f, fillW, h, volumePaint);
        } else {
            volumePaint.setColor(withAlpha(col, 0.21f * opacity));
            canvas.drawRect(0f, 0f, fillW, h, volumePaint);
            int save = canvas.save();
            canvas.clipRect(0f, 0f, fillW, h);
            volumePaint.setStyle(Paint.Style.STROKE);
            volumePaint.setStrokeWidth(3f * d);
            volumePaint.setColor(withAlpha(col, 0.58f * opacity));
            float spacing = 7f * d * 1.41421356f;
            for (float x0 = 0f; x0 <= w + h; x0 += spacing) {
                canvas.drawLine(x0, 0f, x0 - h, h, volumePaint);
            }
            canvas.restoreToCount(save);
            volumePaint.setStyle(Paint.Style.FILL);
            volumePaint.setColor(withAlpha(col, 0.86f * opacity));
            canvas.drawRect(Math.max(0f, fillW - 1f * d), 0f, fillW, h, volumePaint);
        }
    }

    private void drawGlow(Canvas canvas, float w, float h, float d) {
        boolean violet = "violet".equals(Ui.themeId());
        float strength = (violet && volumeAdjusting) ? 0.50f : 0.36f;
        float r = w * 1.2f;
        float cx = w / 2f;
        int c0 = withAlpha(tileColor, strength * glowOpacity);
        int c1 = withAlpha(tileColor, 0f);
        RadialGradient rg = new RadialGradient(cx, h, Math.max(1f, r), new int[] { c0, c1 },
                new float[] { 0f, 0.68f }, Shader.TileMode.CLAMP);
        Matrix m = new Matrix();
        float ys = (h * 0.9f) / Math.max(1f, r);
        m.setScale(1f, Math.max(0.05f, ys), cx, h);
        rg.setLocalMatrix(m);
        volumePaint.setShader(rg);
        volumePaint.setStyle(Paint.Style.FILL);
        canvas.drawRect(0f, 0f, w, h, volumePaint);
        volumePaint.setShader(null);
    }

    private void drawRing(Canvas canvas, float w, float h, float d) {
        float t = clamp01(ringT);
        float scale = 0.5f + 13.5f * t;
        float cx = w / 2f;
        float cy = h - 22f * d;
        float radius = 4f * d * scale;
        float stroke = Math.max(1f, 1.5f * d * scale);
        volumePaint.setShader(null);
        volumePaint.setStyle(Paint.Style.STROKE);
        volumePaint.setStrokeWidth(stroke);
        volumePaint.setColor(withAlpha(tileColor, 0.9f * 0.85f * (1f - t)));
        canvas.drawCircle(cx, cy, radius, volumePaint);
        volumePaint.setStyle(Paint.Style.FILL);
    }

    private void drawReadout(Canvas canvas, float w, float h, float d) {
        String theme = Ui.themeId();
        boolean violet = "violet".equals(theme);
        boolean marathon = "marathon".equals(theme);
        boolean amber = "amber".equals(theme);
        boolean crimson = "crimson".equals(theme);
        float left = (amber ? 14f : 12f) * d;
        float bottom = (marathon || crimson ? 29f : (amber ? 31f : 30f)) * d;

        if (volumeMuted) {
            float mutedSize = (crimson ? 8.5f : 9.5f) * d;
            volumeTextPaint.setTypeface(Ui.typefaceBold());
            volumeTextPaint.setTextSize(mutedSize);
            volumeTextPaint.setColor(Ui.TEXT);
            if (violet) volumeTextPaint.setShadowLayer(12f * d, 0f, 0f, withAlpha(tileColor, 0.55f));
            else volumeTextPaint.setShadowLayer(10f * d, 0f, 2f * d, 0x73000000);
            Paint.FontMetrics fm = volumeTextPaint.getFontMetrics();
            float baseline = h - bottom - fm.descent;
            canvas.drawText("Без звука", left, baseline, volumeTextPaint);
            volumeTextPaint.clearShadowLayer();
            return;
        }

        float numSize = (marathon ? 24f : (amber ? 23f : (violet ? 25f : (crimson ? 20f : 22f)))) * d;
        Typeface tf = violet ? Ui.typeface() : Ui.typefaceBold();
        volumeTextPaint.setTypeface(tf);
        volumeTextPaint.setTextSize(numSize);
        volumeTextPaint.setColor(volumeLevel <= 0 ? Ui.TEXT_SECONDARY : Ui.TEXT);
        if (violet) volumeTextPaint.setShadowLayer(12f * d, 0f, 0f, withAlpha(tileColor, 0.55f));
        else volumeTextPaint.setShadowLayer(10f * d, 0f, 2f * d, 0x73000000);
        String num = String.valueOf(volumeLevel);
        Paint.FontMetrics fm = volumeTextPaint.getFontMetrics();
        float baseline = h - bottom - fm.descent;
        canvas.drawText(num, left, baseline, volumeTextPaint);
        float numW = volumeTextPaint.measureText(num);
        volumeTextPaint.clearShadowLayer();

        volumeUnitPaint.setTypeface(Ui.typefaceBold());
        volumeUnitPaint.setTextSize(9.5f * d);
        volumeUnitPaint.setColor(violet ? Ui.ACCENT_LIGHT : Ui.TEXT_SECONDARY);
        canvas.drawText("%", left + numW + 1f * d, baseline, volumeUnitPaint);
    }

    private void drawArrows(Canvas canvas, float w, float h, float d) {
        boolean amber = "amber".equals(Ui.themeId());
        float right = (amber ? 13f : 11f) * d;
        float bottom = (amber ? 32f : 31f) * d;
        float cy = h - bottom - 4f * d;
        float rightEdge = w - right;
        float leftCx = rightEdge - 14f * d;
        float rightCx = rightEdge - 3f * d;
        float baseOpacity = previewMode ? 0.65f : (volumeAdjusting ? 0.95f : 0.4f);

        boolean leftActive = volumeAdjusting && volumeDir < 0;
        boolean rightActive = volumeAdjusting && volumeDir > 0;
        boolean oppositeLeft = volumeAdjusting && volumeDir > 0;
        boolean oppositeRight = volumeAdjusting && volumeDir < 0;

        drawOneArrow(canvas, leftCx, cy, true, leftActive, oppositeLeft, baseOpacity, d);
        drawOneArrow(canvas, rightCx, cy, false, rightActive, oppositeRight, baseOpacity, d);
    }

    private void drawOneArrow(Canvas canvas, float cx, float cy, boolean left, boolean active,
                              boolean opposite, float baseOpacity, float d) {
        float scale = active ? 1.28f : 1f;
        float alpha = baseOpacity * (opposite ? 0.28f : 1f);
        float hw = 3f * d * scale;
        float hh = 4f * d * scale;
        volumeArrowPaint.setStyle(Paint.Style.FILL);
        if (active) {
            float ghw = 3f * d * 1.95f;
            float ghh = 4f * d * 1.95f;
            buildArrowPath(arrowGlowPath, cx, cy, left, ghw, ghh);
            volumeArrowPaint.setColor(withAlpha(tileColor, 0.34f * baseOpacity));
            canvas.drawPath(arrowGlowPath, volumeArrowPaint);
        }
        buildArrowPath(arrowPath, cx, cy, left, hw, hh);
        int color = active ? Ui.BRIGHT : Ui.TEXT_SECONDARY;
        volumeArrowPaint.setColor(withAlpha(color, alpha));
        canvas.drawPath(arrowPath, volumeArrowPaint);
    }

    private static void buildArrowPath(Path p, float cx, float cy, boolean left, float hw, float hh) {
        p.reset();
        if (left) {
            p.moveTo(cx - hw, cy);
            p.lineTo(cx + hw, cy - hh);
            p.lineTo(cx + hw, cy + hh);
        } else {
            p.moveTo(cx + hw, cy);
            p.lineTo(cx - hw, cy - hh);
            p.lineTo(cx - hw, cy + hh);
        }
        p.close();
    }

    private static final class TileRippleMask extends Drawable {
        private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
        private final Path path = new Path();
        private final float radius;

        TileRippleMask(float radiusPx) {
            radius = radiusPx;
            paint.setColor(0xFFFFFFFF);
            paint.setStyle(Paint.Style.FILL);
        }

        @Override
        public void draw(Canvas canvas) {
            Rect b = getBounds();
            float w = b.width();
            float h = b.height();
            if (w <= 0f || h <= 0f) return;
            DeckBg.pathFor(path, b.left, b.top, w, h, radius, false);
            canvas.drawPath(path, paint);
        }

        @Override
        public void setAlpha(int alpha) {
            paint.setAlpha(alpha);
            invalidateSelf();
        }

        @Override
        public void setColorFilter(ColorFilter colorFilter) {
            paint.setColorFilter(colorFilter);
            invalidateSelf();
        }

        @Override
        public int getOpacity() {
            return PixelFormat.TRANSLUCENT;
        }
    }
}
