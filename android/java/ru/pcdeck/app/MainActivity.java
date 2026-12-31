package ru.pcdeck.app;

import android.app.Activity;
import android.content.ClipData;
import android.content.Context;
import android.content.res.ColorStateList;
import android.content.res.Configuration;
import android.graphics.Color;
import android.graphics.Insets;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.RippleDrawable;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.SystemClock;
import android.text.TextUtils;
import android.util.TypedValue;
import android.view.DragEvent;
import android.view.Gravity;
import android.view.HapticFeedbackConstants;
import android.view.View;
import android.view.Window;
import android.view.WindowInsets;
import android.view.WindowManager;
import android.widget.HorizontalScrollView;
import android.widget.ImageButton;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;
import android.widget.Toast;

import org.json.JSONObject;

import java.util.ArrayList;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;

public class MainActivity extends Activity implements DeckClient.Listener {
    private ButtonStore store;
    private DeckClient client;
    private final List<DeckButton> buttons = new ArrayList<>();
    private final List<DeckButton> serverButtons = new ArrayList<>();
    private final List<String> tileOrder = new ArrayList<>();
    private final List<DeckButton> displayedButtons = new ArrayList<>();
    private String draggingId = null;
    private List<String> dragStartOrder = null;
    private float dragX;
    private float dragY;
    private Handler dragHandler;
    private boolean editMode = false;
    private boolean authDialogShown = false;

    private View root;
    private View header;
    private LinearLayout brand;
    private LinearLayout statusRow;
    private DotGridDrawable backdrop;
    private View statusDot;
    private TextView statusText;
    private ImageButton btnEdit;
    private View offlineBanner;
    private TextView offlineBannerText;
    private View modeBanner;
    private View profileBar;
    private HorizontalScrollView profileScroll;
    private LinearLayout profileRow;
    private TextView btnProfileAdd;
    private ScrollView scrollView;
    private DeckGridView grid;
    private ConnectionDialog connectDialog;
    private SettingsDialog settingsDialog;
    private ProfilesDialog profilesDialog;
    private ProfileEditDialog profileEditDialog;

    private final List<TileView> volumeTiles = new ArrayList<>();
    private int volumeLevel = 50;
    private boolean volumeMuted = false;
    private boolean volumeKnown = false;
    private boolean volumeDragging = false;
    private boolean volumeSetInFlight = false;
    private boolean volumeGetInFlight = false;
    private boolean volumeMuteInFlight = false;
    private boolean volumeMuteQueued = false;
    private Integer volumePendingLevel = null;
    private boolean volumeFlushTimerPending = false;
    private long volumeLastSetAt = 0L;
    private long volumeLastErrorAt = 0L;
    private int volumeGestureSeq = 0;
    private boolean resumed = false;

    private final Runnable volumeFlushRunnable = new Runnable() {
        @Override
        public void run() {
            volumeFlushTimerPending = false;
            if (!volumeSetInFlight) flushVolumeSet();
        }
    };

    private final Runnable volumePollRunnable = new Runnable() {
        @Override
        public void run() {
            if (!resumed) return;
            if (client == null || client.getState() != DeckClient.State.CONNECTED) return;
            requestVolumeGet();
            if (dragHandler != null && resumed) dragHandler.postDelayed(this, 5000L);
        }
    };

    private final TileView.VolumeListener volumeListener = new TileView.VolumeListener() {
        @Override
        public boolean onVolumeSwipeStart(TileView tile) {
            return handleVolumeSwipeStart();
        }

        @Override
        public void onVolumeSwipeMove(TileView tile, int level) {
            handleVolumeSwipeMove(level);
        }

        @Override
        public void onVolumeSwipeEnd(TileView tile, int level) {
            handleVolumeSwipeEnd(level);
        }

        @Override
        public void onVolumeSwipeOffline(TileView tile) {
            volumeOfflineNotice();
        }
    };

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        store = new ButtonStore(this);
        String theme = Ui.normalizeTheme(store.getTheme());
        Ui.applyTheme(theme);
        Ui.setDensity(this);
        setTheme(Ui.styleRes(theme));
        super.onCreate(savedInstanceState);
        setupEdgeToEdge();
        setContentView(R.layout.activity_main);

        buttons.addAll(store.loadButtons());
        serverButtons.addAll(store.loadServerButtons());
        tileOrder.addAll(store.loadOrder());
        int savedVol = store.getVolumeLevel();
        if (savedVol >= 0) {
            volumeLevel = clampVolume(savedVol);
            volumeMuted = store.getVolumeMuted();
            volumeKnown = true;
        }
        dragHandler = new Handler();

        root = findViewById(R.id.root);
        backdrop = new DotGridDrawable(this);
        root.setBackground(backdrop);
        PixelIconView offlineGlyph = findViewById(R.id.offlineGlyph);
        offlineGlyph.setIcon("!");
        offlineGlyph.setColor(Ui.AMBER);
        offlineGlyph.setBackground(Ui.glyphBg(this, Ui.AMBER));
        PixelIconView modeGlyph = findViewById(R.id.modeGlyph);
        modeGlyph.setIcon("✎");
        modeGlyph.setColor(Ui.ACCENT);
        modeGlyph.setBackground(Ui.glyphAzureBg(this));
        statusDot = findViewById(R.id.statusDot);
        statusText = findViewById(R.id.statusText);
        btnEdit = findViewById(R.id.btnEdit);
        btnEdit.setBackground(Ui.iconButtonBg(this, false));
        offlineBanner = findViewById(R.id.offlineBanner);
        offlineBanner.setBackground(Ui.offlineBannerBg(this));
        offlineBannerText = findViewById(R.id.offlineBannerText);
        modeBanner = findViewById(R.id.modeBanner);
        modeBanner.setBackground(Ui.bannerEditBg(this));
        scrollView = (ScrollView) findViewById(R.id.scroll);
        grid = findViewById(R.id.grid);
        grid.setTileSize(store.getTileSize());
        grid.setOnDragListener(gridDragListener);
        View btnSettings = findViewById(R.id.btnSettings);
        btnSettings.setBackground(Ui.iconButtonBg(this, false));
        header = findViewById(R.id.header);
        brand = (LinearLayout) findViewById(R.id.brand);
        statusRow = (LinearLayout) findViewById(R.id.statusRow);
        profileBar = findViewById(R.id.profileBar);
        profileScroll = (HorizontalScrollView) findViewById(R.id.profileScroll);
        profileRow = (LinearLayout) findViewById(R.id.profileRow);
        btnProfileAdd = (TextView) findViewById(R.id.btnProfileAdd);
        applyOrientationLayout();
        root.addOnLayoutChangeListener(new View.OnLayoutChangeListener() {
            @Override
            public void onLayoutChange(View v, int left, int top, int right, int bottom,
                                       int oldLeft, int oldTop, int oldRight, int oldBottom) {
                updateGridViewport();
            }
        });
        if (scrollView != null) {
            scrollView.addOnLayoutChangeListener(new View.OnLayoutChangeListener() {
                @Override
                public void onLayoutChange(View v, int left, int top, int right, int bottom,
                                           int oldLeft, int oldTop, int oldRight, int oldBottom) {
                    updateGridViewport();
                }
            });
        }

        applyInsets();

        btnEdit.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                toggleEditMode(!editMode);
            }
        });
        btnSettings.setOnClickListener(new View.OnClickListener() {

            public void onClick(View v) {
                openSettingsDialog();
            }
        });
        btnProfileAdd.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                openNewProfileDialog();
            }
        });
        offlineBanner.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                openConnectDialog(null);
            }
        });

        renderGrid();

        client = new DeckClient();
        client.setListener(this);
        if (store.getHost().isEmpty()) {
            updateDisconnectedUi();
            root.postDelayed(new Runnable() {
                @Override
                public void run() {
                    if (!isFinishing() && !isDestroyed()) openConnectDialog(null);
                }
            }, 450);
        } else {
            connectFromPrefs();
        }
    }

    private void setupEdgeToEdge() {
        Window w = getWindow();
        w.addFlags(WindowManager.LayoutParams.FLAG_DRAWS_SYSTEM_BAR_BACKGROUNDS);
        w.setStatusBarColor(Color.TRANSPARENT);
        w.setNavigationBarColor(Color.TRANSPARENT);
        if (Build.VERSION.SDK_INT >= 30) {
            w.setDecorFitsSystemWindows(false);
        } else {
            w.getDecorView().setSystemUiVisibility(
                    View.SYSTEM_UI_FLAG_LAYOUT_STABLE
                            | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN
                            | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION);
        }
        if (Build.VERSION.SDK_INT >= 29) {
            w.setStatusBarContrastEnforced(false);
            w.setNavigationBarContrastEnforced(false);
        }
    }

    private void applyInsets() {
        View decor = getWindow().getDecorView();
        final View rootView = root;
        decor.setOnApplyWindowInsetsListener(new View.OnApplyWindowInsetsListener() {
            @Override
            public WindowInsets onApplyWindowInsets(View v, WindowInsets insets) {
                int left;
                int top;
                int right;
                int bottom;
                if (Build.VERSION.SDK_INT >= 30) {
                    Insets sys = insets.getInsets(WindowInsets.Type.systemBars() | WindowInsets.Type.displayCutout());
                    Insets ime = insets.getInsets(WindowInsets.Type.ime());
                    left = sys.left;
                    top = sys.top;
                    right = sys.right;
                    bottom = Math.max(sys.bottom, ime.bottom);
                } else {
                    left = insets.getSystemWindowInsetLeft();
                    top = insets.getSystemWindowInsetTop();
                    right = insets.getSystemWindowInsetRight();
                    bottom = insets.getSystemWindowInsetBottom();
                }
                rootView.setPadding(left, top, right, bottom);
                rootView.post(new Runnable() {
                    @Override
                    public void run() {
                        updateGridViewport();
                    }
                });
                return insets;
            }
        });
        decor.requestApplyInsets();
    }

    private void applyOrientationLayout() {
        boolean land = getResources().getConfiguration().orientation == Configuration.ORIENTATION_LANDSCAPE;
        if (header != null) {
            header.setPadding(
                    Ui.dp(this, land ? 20 : 18),
                    Ui.dp(this, land ? 8 : 16),
                    Ui.dp(this, land ? 20 : 16),
                    Ui.dp(this, land ? 6 : 12));
            if (header instanceof LinearLayout) {
                ((LinearLayout) header).setGravity(land ? Gravity.CENTER_VERTICAL : Gravity.TOP);
            }
        }
        if (brand != null && statusRow != null) {
            brand.setPadding(0, land ? 0 : Ui.dp(this, 2), 0, 0);
            brand.setOrientation(land ? LinearLayout.HORIZONTAL : LinearLayout.VERTICAL);
            brand.setGravity(land ? Gravity.CENTER_VERTICAL : (Gravity.TOP | Gravity.START));
            LinearLayout.LayoutParams sp = (LinearLayout.LayoutParams) statusRow.getLayoutParams();
            sp.width = land ? LinearLayout.LayoutParams.WRAP_CONTENT : LinearLayout.LayoutParams.MATCH_PARENT;
            sp.leftMargin = land ? Ui.dp(this, 14) : 0;
            sp.topMargin = land ? 0 : Ui.dp(this, 11);
            sp.gravity = Gravity.CENTER_VERTICAL;
            statusRow.setLayoutParams(sp);
        }
        if (grid != null) {
            grid.setPadding(
                    Ui.dp(this, 16),
                    Ui.dp(this, land ? 2 : 6),
                    Ui.dp(this, 16),
                    Ui.dp(this, land ? 14 : 28));
            grid.setLandscape(land);
        }
        if (profileBar != null) {
            profileBar.setPadding(
                    Ui.dp(this, land ? 20 : 16),
                    0,
                    Ui.dp(this, land ? 20 : 16),
                    Ui.dp(this, land ? 4 : 8));
        }
        if (profileRow != null) renderProfileBar();
    }

    private void updateGridViewport() {
        if (root == null || grid == null) return;
        int h = scrollView != null ? scrollView.getHeight() : 0;
        if (h <= 0) {
            h = root.getHeight() - root.getPaddingTop() - root.getPaddingBottom();
            if (h <= 0) return;
            if (header != null) h -= header.getHeight();
        }
        if (h > 0) grid.setViewportHeight(h);
    }

    @Override
    public void onConfigurationChanged(Configuration newConfig) {
        super.onConfigurationChanged(newConfig);
        applyOrientationLayout();
        if (scrollView != null) scrollView.scrollTo(0, 0);
        if (root != null) {
            root.post(new Runnable() {
                @Override
                public void run() {
                    updateGridViewport();
                }
            });
        }
    }

    private String deviceName() {
        return Build.MANUFACTURER + " " + Build.MODEL;
    }

    private void connectFromPrefs() {
        String host = store.getHost();
        if (host == null || host.isEmpty()) return;
        client.connect(host, store.getPort(), store.getToken(), deviceName());
    }

    private void renderGrid() {
        grid.removeAllViews();
        volumeTiles.clear();
        List<DeckButton> ordered = buildOrderedTiles();
        displayedButtons.clear();
        displayedButtons.addAll(ordered);
        Set<String> serverIds = new HashSet<>();
        for (DeckButton b : serverButtons) serverIds.add(b.id);
        for (final DeckButton b : ordered) {
            final boolean fromServer = serverIds.contains(b.id);
            final boolean isVol = ActionCatalog.isVolumeButton(b);
            final TileView tile = new TileView(this, false, b.icon, b.label, b.color);
            tile.setEditing(editMode);
            tile.setEditBadge(editMode);
            if (isVol) {
                tile.setVolumeMode(true);
                tile.setVolumeState(volumeLevel, volumeMuted, false);
                tile.setVolumeListener(volumeListener);
                volumeTiles.add(tile);
            }
            if (b.id != null && b.id.equals(draggingId)) tile.setAlpha(0.25f);
            tile.setOnClickListener(new View.OnClickListener() {
                @Override
                public void onClick(View v) {
                    if (editMode) {
                        openEditor(b, fromServer);
                    } else if (isVol) {
                        handleVolumeTap(tile);
                    } else {
                        triggerAction(b, tile);
                    }
                }
            });
            tile.setOnLongClickListener(new View.OnLongClickListener() {
                @Override
                public boolean onLongClick(View v) {
                    if (editMode) {
                        startTileDrag(tile, b.id);
                        return true;
                    }
                    openEditor(b, fromServer);
                    return true;
                }
            });
            grid.addView(tile);
        }
        if (editMode || (buttons.isEmpty() && serverButtons.isEmpty())) {
            TileView add = new TileView(this, true, null, null, 0);
            add.setOnClickListener(new View.OnClickListener() {
                @Override
                public void onClick(View v) {
                    openEditor(null, false);
                }
            });
            grid.addView(add);
        }
    }

    private List<DeckButton> buildOrderedTiles() {
        Map<String, DeckButton> byId = new LinkedHashMap<>();
        for (DeckButton b : buttons) if (b.id != null) byId.put(b.id, b);
        for (DeckButton b : serverButtons) if (b.id != null) byId.put(b.id, b);
        List<DeckButton> ordered = new ArrayList<>();
        Set<String> used = new HashSet<>();
        for (String id : tileOrder) {
            DeckButton b = byId.get(id);
            if (b != null && used.add(id)) ordered.add(b);
        }
        for (DeckButton b : buttons) if (b.id != null && used.add(b.id)) ordered.add(b);
        for (DeckButton b : serverButtons) if (b.id != null && used.add(b.id)) ordered.add(b);
        boolean changed = tileOrder.size() != ordered.size();
        if (!changed) {
            for (int i = 0; i < ordered.size(); i++) {
                if (!ordered.get(i).id.equals(tileOrder.get(i))) {
                    changed = true;
                    break;
                }
            }
        }
        if (changed) {
            tileOrder.clear();
            for (DeckButton b : ordered) tileOrder.add(b.id);
            store.saveOrder(tileOrder);
        }
        return ordered;
    }

    private final View.OnDragListener gridDragListener = new View.OnDragListener() {
        @Override
        public boolean onDrag(View v, DragEvent event) {
            return handleGridDrag(event);
        }
    };

    private final Runnable dragAutoScroll = new Runnable() {
        @Override
        public void run() {
            if (draggingId == null || scrollView == null) return;
            int top = scrollView.getScrollY();
            int bottom = top + scrollView.getHeight();
            int edge = Ui.dp(MainActivity.this, 56);
            int step = Ui.dp(MainActivity.this, 6);
            int dy = 0;
            if (!Float.isNaN(dragY)) {
                if (dragY < top + edge) dy = -step;
                else if (dragY > bottom - edge) dy = step;
            }
            if (dy != 0) {
                scrollView.scrollBy(0, dy);
                dragY -= dy;
                int target = tileIndexAt(dragX, dragY);
                if (target >= 0) moveDraggedTo(target);
            }
            dragHandler.postDelayed(this, 16);
        }
    };

    private void startTileDrag(View tile, String id) {
        if (!editMode || draggingId != null || id == null || Build.VERSION.SDK_INT < 24) return;
        try {
            draggingId = id;
            dragStartOrder = new ArrayList<>(tileOrder);
            ClipData data = ClipData.newPlainText("pcdeck-tile", id);
            boolean started = tile.startDragAndDrop(data, new View.DragShadowBuilder(tile), id, 0);
            if (!started) {
                draggingId = null;
                dragStartOrder = null;
            } else {
                tile.setAlpha(0.25f);
                tile.performHapticFeedback(HapticFeedbackConstants.LONG_PRESS);
            }
        } catch (Exception e) {
            draggingId = null;
            dragStartOrder = null;
        }
    }

    private boolean handleGridDrag(DragEvent event) {
        switch (event.getAction()) {
            case DragEvent.ACTION_DRAG_STARTED:
                if (draggingId != null && draggingId.equals(event.getLocalState())) {
                    dragX = Float.NaN;
                    dragY = Float.NaN;
                    dragHandler.removeCallbacks(dragAutoScroll);
                    dragHandler.postDelayed(dragAutoScroll, 16);
                    return true;
                }
                return false;
            case DragEvent.ACTION_DRAG_LOCATION:
                if (draggingId != null) {
                    dragX = event.getX();
                    dragY = event.getY();
                    int target = tileIndexAt(dragX, dragY);
                    if (target >= 0) moveDraggedTo(target);
                }
                return true;
            case DragEvent.ACTION_DROP:
                if (draggingId == null) return false;
                dragHandler.removeCallbacks(dragAutoScroll);
                int target = tileIndexAt(event.getX(), event.getY());
                if (target >= 0) moveDraggedTo(target);
                draggingId = null;
                dragStartOrder = null;
                store.saveOrder(tileOrder);
                grid.performHapticFeedback(HapticFeedbackConstants.KEYBOARD_TAP);
                renderGrid();
                return true;
            case DragEvent.ACTION_DRAG_ENDED:
                dragHandler.removeCallbacks(dragAutoScroll);
                if (draggingId != null) {
                    if (!event.getResult() && dragStartOrder != null) {
                        tileOrder.clear();
                        tileOrder.addAll(dragStartOrder);
                        store.saveOrder(tileOrder);
                    }
                    draggingId = null;
                    dragStartOrder = null;
                    renderGrid();
                }
                return true;
            default:
                return true;
        }
    }

    private int tileIndexAt(float x, float y) {
        int count = displayedButtons.size();
        int children = grid.getChildCount();
        if (count <= 0 || children == 0) return -1;
        int limit = Math.min(count, children);
        int best = -1;
        float bestDist = Float.MAX_VALUE;
        for (int i = 0; i < limit; i++) {
            View ch = grid.getChildAt(i);
            if (x >= ch.getLeft() && x <= ch.getRight() && y >= ch.getTop() && y <= ch.getBottom()) return i;
            float cx = (ch.getLeft() + ch.getRight()) / 2f;
            float cy = (ch.getTop() + ch.getBottom()) / 2f;
            float dx = x - cx;
            float dy = y - cy;
            float dist = dx * dx + dy * dy;
            if (dist < bestDist) {
                bestDist = dist;
                best = i;
            }
        }
        return best;
    }

    private void moveDraggedTo(int target) {
        if (draggingId == null || displayedButtons.isEmpty()) return;
        int from = -1;
        for (int i = 0; i < displayedButtons.size(); i++) {
            if (draggingId.equals(displayedButtons.get(i).id)) {
                from = i;
                break;
            }
        }
        if (from < 0) return;
        if (target < 0) target = 0;
        if (target >= displayedButtons.size()) target = displayedButtons.size() - 1;
        if (target == from) return;
        DeckButton moved = displayedButtons.remove(from);
        displayedButtons.add(target, moved);
        tileOrder.clear();
        for (DeckButton b : displayedButtons) tileOrder.add(b.id);
        renderGrid();
    }

    private void triggerAction(final DeckButton b, final TileView tile) {
        if (client.getState() != DeckClient.State.CONNECTED) {
            if (!store.getHost().isEmpty()) {
                toast("Нет связи с ПК");
                client.reconnectNow();
            } else {
                openConnectDialog(null);
            }
            return;
        }
        if ("power".equals(b.action)) {
            String command = b.params != null ? b.params.optString("command", "") : "";
            PowerDialog d = new PowerDialog(this, command, new PowerDialog.Listener() {
                @Override
                public void onConfirm() {
                    dispatchAction(b, tile);
                }
            });
            d.show();
            return;
        }
        dispatchAction(b, tile);
    }

    private void dispatchAction(DeckButton b, TileView tile) {
        tile.performHapticFeedback(HapticFeedbackConstants.KEYBOARD_TAP);
        tile.pulse();
        client.sendAction(b.action, b.params, new DeckClient.ActionCallback() {
            @Override
            public void onResult(boolean ok, String message, String error) {
                if (!ok) {
                    toast(error != null && error.length() > 0 ? error : "Не удалось выполнить действие");
                    return;
                }
                if (message != null && message.length() > 0) toast(message);
            }
        });
    }

    private static int clampVolume(int v) {
        if (v < 0) return 0;
        if (v > 100) return 100;
        return v;
    }

    private static boolean volumeStateIn(JSONObject data) {
        return data != null && data.has("volume") && !data.isNull("volume");
    }

    private static JSONObject volumeParams(String command, Integer level) {
        JSONObject p = new JSONObject();
        try {
            p.put("command", command);
            if (level != null) p.put("level", level.intValue());
        } catch (Exception ignored) {
        }
        return p;
    }

    private boolean hasVolumeTile() {
        return !volumeTiles.isEmpty();
    }

    private void saveVolumeState() {
        if (store != null && volumeKnown) store.saveVolumeState(volumeLevel, volumeMuted);
    }

    private void updateAllVolumeTiles(boolean animate) {
        for (TileView t : volumeTiles) t.setVolumeState(volumeLevel, volumeMuted, animate);
    }

    private void applyVolumeServer(int level, boolean muted, boolean animate) {
        boolean wasKnown = volumeKnown;
        int lv = clampVolume(level);
        boolean changed = (lv != volumeLevel) || (muted != volumeMuted);
        volumeLevel = lv;
        volumeMuted = muted;
        volumeKnown = true;
        if (changed || !wasKnown) saveVolumeState();
        updateAllVolumeTiles(animate);
    }

    private void volumeOfflineNotice() {
        if (store.getHost().isEmpty()) {
            openConnectDialog(null);
            return;
        }
        toast("Нет связи с ПК");
        if (client != null && client.getState() == DeckClient.State.DISCONNECTED) client.reconnectNow();
    }

    private void volumeActionError(String msg) {
        long now = SystemClock.uptimeMillis();
        if (now - volumeLastErrorAt < 1400L) return;
        volumeLastErrorAt = now;
        toast(msg != null && msg.length() > 0 ? msg : "Не удалось изменить громкость");
    }

    private void volumeRequestFailed() {
        long now = SystemClock.uptimeMillis();
        if (now - volumeLastErrorAt >= 1400L) {
            volumeLastErrorAt = now;
            toast("Нет связи с ПК");
        }
        if (client != null && client.getState() == DeckClient.State.DISCONNECTED) client.reconnectNow();
    }

    private void requestVolumeGet() {
        if (!resumed || isFinishing() || isDestroyed()) return;
        if (client == null || client.getState() != DeckClient.State.CONNECTED) return;
        if (volumeDragging || volumeGetInFlight || volumeSetInFlight || volumeMuteInFlight) return;
        if (!hasVolumeTile()) return;
        volumeGetInFlight = true;
        final int seq = volumeGestureSeq;
        client.sendAction("volume", volumeParams("get", null), new DeckClient.ActionCallback() {
            @Override
            public void onResult(boolean ok, String message, String error) {
                onResult(ok, message, error, null);
            }

            @Override
            public void onResult(boolean ok, String message, String error, JSONObject data) {
                volumeGetInFlight = false;
                if (!ok) {
                    if (data == null) volumeRequestFailed();
                    return;
                }
                if (!volumeStateIn(data)) return;
                if (seq != volumeGestureSeq || volumeDragging || volumePendingLevel != null
                        || volumeSetInFlight || volumeMuteInFlight) return;
                applyVolumeServer(data.optInt("volume", volumeLevel),
                        data.optBoolean("muted", volumeMuted), true);
            }
        });
    }

    private void flushVolumeSet() {
        volumeFlushTimerPending = false;
        if (dragHandler != null) dragHandler.removeCallbacks(volumeFlushRunnable);
        Integer pending = volumePendingLevel;
        if (pending == null) return;
        if (client == null || client.getState() != DeckClient.State.CONNECTED) {
            volumePendingLevel = null;
            return;
        }
        if (volumeSetInFlight) return;
        final int lv = clampVolume(pending.intValue());
        volumePendingLevel = null;
        volumeSetInFlight = true;
        volumeLastSetAt = SystemClock.uptimeMillis();
        final int seq = volumeGestureSeq;
        client.sendAction("volume", volumeParams("set", Integer.valueOf(lv)), new DeckClient.ActionCallback() {
            @Override
            public void onResult(boolean ok, String message, String error) {
                onResult(ok, message, error, null);
            }

            @Override
            public void onResult(boolean ok, String message, String error, JSONObject data) {
                volumeSetInFlight = false;
                if (!ok) {
                    if (data == null) volumeRequestFailed();
                    else volumeActionError(error);
                    if (volumePendingLevel != null) flushVolumeSet();
                    return;
                }
                if (!volumeDragging && volumePendingLevel == null && !volumeSetInFlight
                        && seq == volumeGestureSeq && volumeStateIn(data)) {
                    applyVolumeServer(data.optInt("volume", volumeLevel),
                            data.optBoolean("muted", volumeMuted), true);
                }
                if (volumePendingLevel != null) flushVolumeSet();
            }
        });
    }

    private void scheduleVolumeSet(int level, boolean immediate) {
        volumePendingLevel = Integer.valueOf(clampVolume(level));
        if (dragHandler == null) {
            if (!volumeSetInFlight) flushVolumeSet();
            return;
        }
        if (immediate) {
            dragHandler.removeCallbacks(volumeFlushRunnable);
            volumeFlushTimerPending = false;
            if (!volumeSetInFlight) flushVolumeSet();
            return;
        }
        if (volumeSetInFlight || volumeFlushTimerPending) return;
        long wait = 75L - (SystemClock.uptimeMillis() - volumeLastSetAt);
        if (wait <= 0L) {
            flushVolumeSet();
            return;
        }
        volumeFlushTimerPending = true;
        dragHandler.postDelayed(volumeFlushRunnable, wait);
    }

    private boolean handleVolumeSwipeStart() {
        if (client == null || client.getState() != DeckClient.State.CONNECTED) return false;
        volumeDragging = true;
        volumeGestureSeq++;
        volumePendingLevel = null;
        if (dragHandler != null) dragHandler.removeCallbacks(volumeFlushRunnable);
        volumeFlushTimerPending = false;
        return true;
    }

    private void handleVolumeSwipeMove(int level) {
        if (!volumeDragging) return;
        int lv = clampVolume(level);
        boolean changed = lv != volumeLevel;
        boolean wasMuted = volumeMuted;
        if (lv > 0 && volumeMuted) volumeMuted = false;
        if (changed || wasMuted != volumeMuted) {
            volumeLevel = lv;
            volumeKnown = true;
            saveVolumeState();
            updateAllVolumeTiles(true);
        }
        scheduleVolumeSet(lv, false);
    }

    private void handleVolumeSwipeEnd(int level) {
        if (!volumeDragging) return;
        volumeDragging = false;
        volumeGestureSeq++;
        int lv = clampVolume(level);
        boolean changed = lv != volumeLevel;
        boolean wasMuted = volumeMuted;
        if (lv > 0 && volumeMuted) volumeMuted = false;
        if (changed || wasMuted != volumeMuted) {
            volumeLevel = lv;
            volumeKnown = true;
            saveVolumeState();
            updateAllVolumeTiles(true);
        }
        scheduleVolumeSet(lv, true);
    }

    private void sendVolumeMute(final int seq) {
        if (client == null || client.getState() != DeckClient.State.CONNECTED) {
            volumeMuteInFlight = false;
            volumeMuteQueued = false;
            return;
        }
        volumeMuteInFlight = true;
        client.sendAction("volume", volumeParams("mute", null), new DeckClient.ActionCallback() {
            @Override
            public void onResult(boolean ok, String message, String error) {
                onResult(ok, message, error, null);
            }

            @Override
            public void onResult(boolean ok, String message, String error, JSONObject data) {
                volumeMuteInFlight = false;
                if (!ok) {
                    volumeMuteQueued = false;
                    if (data == null) {
                        volumeRequestFailed();
                    } else {
                        volumeActionError(error);
                        requestVolumeGet();
                    }
                    return;
                }
                if (volumeMuteQueued) {
                    volumeMuteQueued = false;
                    sendVolumeMute(volumeGestureSeq);
                    return;
                }
                if (!volumeDragging && !volumeSetInFlight && volumePendingLevel == null
                        && seq == volumeGestureSeq && volumeStateIn(data)) {
                    applyVolumeServer(data.optInt("volume", volumeLevel),
                            data.optBoolean("muted", volumeMuted), true);
                }
            }
        });
    }

    private void handleVolumeTap(final TileView tile) {
        if (client == null || client.getState() != DeckClient.State.CONNECTED) {
            volumeOfflineNotice();
            return;
        }
        volumeGestureSeq++;
        volumeMuted = !volumeMuted;
        volumeKnown = true;
        saveVolumeState();
        updateAllVolumeTiles(true);
        tile.pulse();
        tile.startVolumeFx();
        tile.performHapticFeedback(HapticFeedbackConstants.KEYBOARD_TAP);
        if (volumeMuteInFlight) {
            volumeMuteQueued = true;
        } else {
            sendVolumeMute(volumeGestureSeq);
        }
    }

    private void startVolumePolling() {
        if (dragHandler == null) return;
        dragHandler.removeCallbacks(volumePollRunnable);
        if (resumed && client != null && client.getState() == DeckClient.State.CONNECTED) {
            dragHandler.postDelayed(volumePollRunnable, 5000L);
        }
    }

    private void stopVolumePolling() {
        if (dragHandler != null) dragHandler.removeCallbacks(volumePollRunnable);
    }

    private void applyEditModeUi() {
        btnEdit.setImageResource(editMode ? R.drawable.ic_check : R.drawable.ic_edit);
        btnEdit.setBackground(Ui.iconButtonBg(this, editMode));
        btnEdit.setImageTintList(ColorStateList.valueOf(editMode ? Ui.ACCENT : Ui.TEXT));
        modeBanner.setVisibility(editMode ? View.VISIBLE : View.GONE);
    }

    private void toggleEditMode(boolean on) {
        editMode = on;
        applyEditModeUi();
        renderGrid();
    }

    private Drawable profileChipBg(Context ctx, boolean active) {
        float radius = Ui.dp(ctx, 12);
        int sw = Math.max(1, Ui.dp(ctx, 1));
        if (active) {
            return new DeckBg(radius, Ui.FIELD)
                    .tint(Ui.alpha(Ui.ACCENT, 0x1F), Ui.alpha(Ui.ACCENT, 0x08))
                    .stroke(sw, Ui.alpha(Ui.ACCENT, 0xA6))
                    .decorate(Ui.alpha(Ui.ACCENT, 200), Ui.alpha(Ui.ACCENT, 90));
        }
        return new DeckBg(radius, Ui.FIELD)
                .stroke(sw, Ui.STROKE2)
                .decorate(Ui.alpha(Ui.ACCENT, 200), Ui.alpha(Ui.ACCENT, 80));
    }

    private Drawable profileAddBg(Context ctx) {
        float radius = Ui.dp(ctx, 12);
        int sw = Math.max(1, Ui.dp(ctx, 1));
        return new DeckBg(radius, Ui.FIELD)
                .tint(Ui.alpha(Ui.ACCENT, 0x12), Ui.alpha(Ui.ACCENT, 0x05))
                .stroke(sw, Ui.alpha(Ui.ACCENT, 0x66))
                .decorate(Ui.alpha(Ui.ACCENT, 200), Ui.alpha(Ui.ACCENT, 90));
    }

    private void renderProfileBar() {
        if (profileRow == null || profileScroll == null || btnProfileAdd == null) return;
        final Context ctx = this;
        boolean land = getResources().getConfiguration().orientation == Configuration.ORIENTATION_LANDSCAPE;
        int chipH = Ui.dp(ctx, land ? 32 : 36);
        int chipPad = Ui.dp(ctx, land ? 12 : 14);
        int addSize = Ui.dp(ctx, land ? 32 : 36);
        int gap = Ui.dp(ctx, 8);

        profileRow.removeAllViews();
        List<DeckProfile> profiles = store.loadProfiles();
        String activeId = store.getActiveProfileId();
        View activeChip = null;
        for (int i = 0; i < profiles.size(); i++) {
            final DeckProfile p = profiles.get(i);
            final boolean active = p.id != null && p.id.equals(activeId);
            TextView chip = new TextView(ctx);
            chip.setText(p.name);
            chip.setSingleLine(true);
            chip.setEllipsize(TextUtils.TruncateAt.END);
            chip.setMaxWidth(Ui.dp(ctx, 168));
            chip.setGravity(Gravity.CENTER);
            chip.setIncludeFontPadding(false);
            chip.setPadding(chipPad, 0, chipPad, 0);
            chip.setTextSize(TypedValue.COMPLEX_UNIT_SP, 11.5f);
            chip.setTypeface(Ui.typefaceBold());
            chip.setLetterSpacing(0.02f);
            chip.setTextColor(active ? Ui.TEXT : Ui.TEXT_SECONDARY);
            chip.setClickable(true);
            chip.setFocusable(true);
            chip.setContentDescription((active ? "Активный профиль " : "Профиль ") + p.name);
            chip.setBackground(new RippleDrawable(ColorStateList.valueOf(0x2EFFFFFF), profileChipBg(ctx, active), null));
            LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.WRAP_CONTENT, chipH);
            if (i > 0) lp.leftMargin = gap;
            chip.setLayoutParams(lp);
            chip.setOnClickListener(new View.OnClickListener() {
                @Override
                public void onClick(View v) {
                    if (active) {
                        openProfilesDialog();
                    } else {
                        switchProfile(p.id);
                    }
                }
            });
            profileRow.addView(chip);
            if (active) activeChip = chip;
        }

        LinearLayout.LayoutParams addLp = (LinearLayout.LayoutParams) btnProfileAdd.getLayoutParams();
        addLp.width = addSize;
        addLp.height = addSize;
        addLp.leftMargin = gap;
        btnProfileAdd.setLayoutParams(addLp);
        btnProfileAdd.setIncludeFontPadding(false);
        btnProfileAdd.setTypeface(Ui.typefaceBold());
        btnProfileAdd.setTextSize(TypedValue.COMPLEX_UNIT_SP, land ? 18f : 20f);
        btnProfileAdd.setTextColor(Ui.ACCENT);
        btnProfileAdd.setBackground(new RippleDrawable(ColorStateList.valueOf(0x2EFFFFFF), profileAddBg(ctx), null));

        if (activeChip != null) {
            final View target = activeChip;
            profileScroll.post(new Runnable() {
                @Override
                public void run() {
                    if (profileScroll == null || target.getParent() == null) return;
                    int left = target.getLeft() - Ui.dp(MainActivity.this, 12);
                    if (left < 0) left = 0;
                    if (profileScroll.getScrollX() != left) profileScroll.smoothScrollTo(left, 0);
                }
            });
        }
    }

    private void persistCurrentProfile() {
        if (store == null) return;
        store.saveButtons(buttons);
        store.saveOrder(tileOrder);
    }

    private void loadActiveProfileIntoDeck() {
        DeckProfile active = store.getActiveProfile();
        buttons.clear();
        tileOrder.clear();
        if (active != null) {
            if (active.buttons != null) buttons.addAll(active.buttons);
            if (active.order != null) tileOrder.addAll(active.order);
        }
        editMode = false;
        applyEditModeUi();
        renderProfileBar();
        renderGrid();
        if (scrollView != null) scrollView.scrollTo(0, 0);
        if (hasVolumeTile()) requestVolumeGet();
    }

    private void switchProfile(String id) {
        if (id == null) return;
        String activeId = store.getActiveProfileId();
        if (id.equals(activeId)) {
            if (profilesDialog != null && profilesDialog.isShowing()) profilesDialog.refresh();
            return;
        }
        persistCurrentProfile();
        store.setActiveProfile(id);
        loadActiveProfileIntoDeck();
        DeckProfile now = store.getActiveProfile();
        String name = now != null ? now.name : "";
        if (name.length() > 0) toast("Профиль · " + name);
        if (profilesDialog != null && profilesDialog.isShowing()) profilesDialog.refresh();
    }

    private void openProfilesDialog() {
        if (profilesDialog != null && profilesDialog.isShowing()) {
            profilesDialog.refresh();
            return;
        }
        profilesDialog = new ProfilesDialog(this, new ProfilesDialog.Listener() {
            @Override
            public void onSwitchProfile(String id) {
                switchProfile(id);
            }

            @Override
            public void onRenameProfile(String id) {
                openRenameProfileDialog(id);
            }

            @Override
            public void onDeleteProfile(String id) {
                deleteProfileById(id);
            }

            @Override
            public void onNewProfile() {
                openNewProfileDialog();
            }
        });
        profilesDialog.show();
    }

    private void openNewProfileDialog() {
        String suggested = store.suggestProfileName();
        if (profileEditDialog != null && profileEditDialog.isShowing()) profileEditDialog.dismiss();
        profileEditDialog = new ProfileEditDialog(this, null, suggested, new ProfileEditDialog.Listener() {
            @Override
            public void onSaved(String name, boolean copyCurrent) {
                persistCurrentProfile();
                DeckProfile created = store.createProfile(name, copyCurrent);
                loadActiveProfileIntoDeck();
                String n = created != null ? created.name : name;
                toast("Профиль создан · " + n);
                if (profilesDialog != null && profilesDialog.isShowing()) profilesDialog.refresh();
            }
        });
        profileEditDialog.show();
    }

    private void openRenameProfileDialog(final String id) {
        DeckProfile target = null;
        List<DeckProfile> profiles = store.loadProfiles();
        for (DeckProfile p : profiles) {
            if (p.id != null && p.id.equals(id)) {
                target = p;
                break;
            }
        }
        if (target == null) return;
        if (profileEditDialog != null && profileEditDialog.isShowing()) profileEditDialog.dismiss();
        profileEditDialog = new ProfileEditDialog(this, id, target.name, new ProfileEditDialog.Listener() {
            @Override
            public void onSaved(String name, boolean copyCurrent) {
                if (store.renameProfile(id, name)) {
                    renderProfileBar();
                    toast("Профиль переименован");
                }
                if (profilesDialog != null && profilesDialog.isShowing()) profilesDialog.refresh();
            }
        });
        profileEditDialog.show();
    }

    private void deleteProfileById(String id) {
        if (id == null) return;
        String activeId = store.getActiveProfileId();
        boolean deletingActive = id.equals(activeId);
        persistCurrentProfile();
        boolean ok = store.deleteProfile(id);
        if (!ok) {
            if (profilesDialog != null && profilesDialog.isShowing()) profilesDialog.refresh();
            return;
        }
        if (deletingActive) {
            loadActiveProfileIntoDeck();
        } else {
            renderProfileBar();
        }
        toast("Профиль удалён");
        if (profilesDialog != null && profilesDialog.isShowing()) profilesDialog.refresh();
    }

    private void openEditor(DeckButton b, final boolean fromServer) {
        ButtonEditorDialog d = new ButtonEditorDialog(this, b, fromServer, new ButtonEditorDialog.Listener() {
            @Override
            public void onSaved(DeckButton button) {
                if (fromServer) {
                    client.sendEditButton(button, new DeckClient.ActionCallback() {
                        @Override
                        public void onResult(boolean ok, String message, String error) {
                            if (ok) {
                                toast(message != null && message.length() > 0 ? message : "Кнопка сохранена");
                            } else {
                                toast(error != null && error.length() > 0 ? error : "Не удалось сохранить кнопку");
                            }
                        }
                    });
                    return;
                }
                int idx = -1;
                for (int i = 0; i < buttons.size(); i++) {
                    if (buttons.get(i).id.equals(button.id)) {
                        idx = i;
                        break;
                    }
                }
                boolean added = idx < 0;
                if (added) buttons.add(button);
                else buttons.set(idx, button);
                store.saveButtons(buttons);
                renderGrid();
                toast(added ? "Кнопка добавлена" : "Кнопка сохранена");
                if (ActionCatalog.isVolumeButton(button)) requestVolumeGet();
            }

            @Override
            public void onDeleted(DeckButton button) {
                for (int i = 0; i < buttons.size(); i++) {
                    if (buttons.get(i).id.equals(button.id)) {
                        buttons.remove(i);
                        break;
                    }
                }
                store.saveButtons(buttons);
                renderGrid();
                toast("Кнопка удалена");
            }
        });
        d.show();
    }

    private void openConnectDialog(String error) {
        if (connectDialog != null && connectDialog.isShowing()) connectDialog.dismiss();
        connectDialog = new ConnectionDialog(this, store.getHost(), store.getPort(), store.getToken(), error,
                new ConnectionDialog.OnConnectListener() {
                    @Override
                    public void onConnect(String host, int port, String token) {
                        store.saveConnection(host, port, token);
                        client.connect(host, port, token, deviceName());
                    }
                });
        connectDialog.show();
    }

    private void openSettingsDialog() {
        if (settingsDialog != null && settingsDialog.isShowing()) settingsDialog.dismiss();
        String summary = statusText != null ? statusText.getText().toString() : "";
        List<DeckProfile> profiles = store.loadProfiles();
        DeckProfile active = store.getActiveProfile();
        String profilesSummary = "Профилей: " + profiles.size()
                + (active != null ? " · «" + active.name + "»" : "");
        settingsDialog = new SettingsDialog(this, store.getTileSize(), summary, profilesSummary,
                new SettingsDialog.Listener() {
            @Override
            public void onThemeSelected(String id) {
                chooseTheme(id);
            }

            @Override
            public void onTileSizeSelected(int size) {
                store.saveTileSize(size);
                if (grid != null) grid.setTileSize(size);
            }

            @Override
            public void onOpenProfiles() {
                openProfilesDialog();
            }

            @Override
            public void onOpenConnection() {
                openConnectDialog(null);
            }
        });
        settingsDialog.show();
    }

    private void chooseTheme(String id) {
        final String theme = Ui.normalizeTheme(id);
        if (theme.equals(Ui.themeId())) return;
        store.saveTheme(theme);
        Ui.applyTheme(theme);
        if (client != null && client.getState() == DeckClient.State.CONNECTED) {
            client.sendTheme(theme, new DeckClient.ActionCallback() {
                @Override
                public void onResult(boolean ok, String message, String error) {
                    if (!isFinishing() && !isDestroyed()) recreate();
                }
            });
        } else {
            recreate();
        }
    }

    private void updateDisconnectedUi() {
        statusDot.setBackgroundResource(R.drawable.dot_offline);
        statusText.setTextColor(Ui.TEXT_SECONDARY);
        if (store.getHost().isEmpty()) {
            statusText.setText("Не подключено");
            offlineBannerText.setText("Подключите ПК — нажмите, чтобы настроить");
        } else {
            statusText.setText("Не в сети");
            offlineBannerText.setText("ПК не в сети — нажмите, чтобы подключиться");
        }
        offlineBanner.setVisibility(View.VISIBLE);
    }

    @Override
    public void onStateChanged(DeckClient.State state, String detail) {
        if (state != DeckClient.State.CONNECTED) stopVolumePolling();
        switch (state) {
            case CONNECTED: {
                statusDot.setBackgroundResource(R.drawable.dot_online);
                statusText.setTextColor(Ui.TEXT);
                String pc = detail != null ? detail : "";
                statusText.setText(pc.length() > 0 ? "Онлайн · " + pc : "Онлайн");
                if (pc.length() > 0) store.savePcName(pc);
                offlineBanner.setVisibility(View.GONE);
                authDialogShown = false;
                requestVolumeGet();
                startVolumePolling();
                break;
            }
            case CONNECTING: {
                statusDot.setBackgroundResource(R.drawable.dot_connecting);
                statusText.setTextColor(Ui.AMBER);
                statusText.setText("Подключение…");
                offlineBanner.setVisibility(View.GONE);
                authDialogShown = false;
                break;
            }
            case AUTH_FAILED: {
                statusDot.setBackgroundResource(R.drawable.dot_error);
                statusText.setTextColor(Ui.DANGER);
                statusText.setText("Неверный код подключения");
                offlineBannerText.setText("Неверный код — нажмите, чтобы исправить");
                offlineBanner.setVisibility(View.VISIBLE);
                if (!authDialogShown) {
                    authDialogShown = true;
                    String msg = detail != null && detail.length() > 0 ? detail : "Неверный код подключения";
                    openConnectDialog(msg);
                }
                break;
            }
            case DISCONNECTED:
            default: {
                updateDisconnectedUi();
                authDialogShown = false;
                volumePendingLevel = null;
                volumeFlushTimerPending = false;
                if (dragHandler != null) dragHandler.removeCallbacks(volumeFlushRunnable);
                break;
            }
        }
    }

    @Override
    public void onProgramsChanged(List<DeckButton> programs) {
        serverButtons.clear();
        if (programs != null) {
            for (DeckButton b : programs) {
                if (b != null && !ButtonStore.isRemovedButton(b)) serverButtons.add(b);
            }
        }
        store.saveServerButtons(serverButtons);
        renderGrid();
    }

    @Override
    public void onThemeChanged(String theme) {
        if (store == null) return;
        String id = Ui.normalizeTheme(theme);
        store.saveTheme(id);
        if (id.equals(Ui.themeId())) return;
        Ui.applyTheme(id);
        recreate();
    }

    @Override
    protected void onResume() {
        super.onResume();
        resumed = true;
        if (backdrop != null) backdrop.setRunning(true);
        if (client != null && store != null && !store.getHost().isEmpty()) {
            if (client.getState() == DeckClient.State.DISCONNECTED) {
                client.reconnectNow();
            } else if (client.getState() == DeckClient.State.CONNECTED) {
                requestVolumeGet();
                startVolumePolling();
            }
        }
    }

    @Override
    protected void onPause() {
        resumed = false;
        stopVolumePolling();
        persistCurrentProfile();
        if (backdrop != null) backdrop.setRunning(false);
        super.onPause();
    }

    @Override
    public void onBackPressed() {
        if (editMode) {
            toggleEditMode(false);
            return;
        }
        super.onBackPressed();
    }

    @Override
    protected void onDestroy() {
        if (dragHandler != null) dragHandler.removeCallbacksAndMessages(null);
        if (settingsDialog != null && settingsDialog.isShowing()) settingsDialog.dismiss();
        if (profileEditDialog != null && profileEditDialog.isShowing()) profileEditDialog.dismiss();
        if (profilesDialog != null && profilesDialog.isShowing()) profilesDialog.dismiss();
        if (client != null) client.release();
        super.onDestroy();
    }

    private void toast(String msg) {
        Toast.makeText(getApplicationContext(), msg, Toast.LENGTH_SHORT).show();
    }
}
