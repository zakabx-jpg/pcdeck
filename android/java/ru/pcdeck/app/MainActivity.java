package ru.pcdeck.app;

import android.app.Activity;
import android.content.Context;
import android.content.res.ColorStateList;
import android.graphics.Color;
import android.graphics.Insets;
import android.os.Build;
import android.os.Bundle;
import android.view.HapticFeedbackConstants;
import android.view.View;
import android.view.Window;
import android.view.WindowInsets;
import android.view.WindowManager;
import android.widget.ImageButton;
import android.widget.TextView;
import android.widget.Toast;

import java.util.ArrayList;
import java.util.List;

public class MainActivity extends Activity implements DeckClient.Listener {
    private ButtonStore store;
    private DeckClient client;
    private final List<DeckButton> buttons = new ArrayList<>();
    private final List<DeckButton> serverButtons = new ArrayList<>();
    private boolean editMode = false;
    private boolean authDialogShown = false;

    private View root;
    private View statusDot;
    private TextView statusText;
    private ImageButton btnEdit;
    private View offlineBanner;
    private TextView offlineBannerText;
    private View modeBanner;
    private DeckGridView grid;
    private ConnectionDialog connectDialog;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setupEdgeToEdge();
        setContentView(R.layout.activity_main);

        store = new ButtonStore(this);
        buttons.addAll(store.loadButtons());
        serverButtons.addAll(store.loadServerButtons());

        root = findViewById(R.id.root);
        statusDot = findViewById(R.id.statusDot);
        statusText = findViewById(R.id.statusText);
        btnEdit = findViewById(R.id.btnEdit);
        offlineBanner = findViewById(R.id.offlineBanner);
        offlineBannerText = findViewById(R.id.offlineBannerText);
        modeBanner = findViewById(R.id.modeBanner);
        grid = findViewById(R.id.grid);
        View btnSettings = findViewById(R.id.btnSettings);

        applyInsets();

        btnEdit.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                toggleEditMode(!editMode);
            }
        });
        btnSettings.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                openConnectDialog(null);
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
                return insets;
            }
        });
        decor.requestApplyInsets();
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
        for (final DeckButton b : buttons) {
            final TileView tile = new TileView(this, false, b.icon, b.label, b.color);
            tile.setEditBadge(editMode);
            tile.setOnClickListener(new View.OnClickListener() {
                @Override
                public void onClick(View v) {
                    if (editMode) {
                        openEditor(b);
                    } else {
                        triggerAction(b, tile);
                    }
                }
            });
            tile.setOnLongClickListener(new View.OnLongClickListener() {
                @Override
                public boolean onLongClick(View v) {
                    openEditor(b);
                    return true;
                }
            });
            grid.addView(tile);
        }
        for (final DeckButton b : serverButtons) {
            final TileView tile = new TileView(this, false, b.icon, b.label, b.color);
            tile.setEditBadge(false);
            tile.setOnClickListener(new View.OnClickListener() {
                @Override
                public void onClick(View v) {
                    if (editMode) {
                        toast("Кнопка с компьютера — измените её в PC Deck Server");
                    } else {
                        triggerAction(b, tile);
                    }
                }
            });
            tile.setOnLongClickListener(new View.OnLongClickListener() {
                @Override
                public boolean onLongClick(View v) {
                    toast("Кнопка с компьютера — измените её в PC Deck Server");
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
                    openEditor(null);
                }
            });
            grid.addView(add);
        }
    }

    private void triggerAction(DeckButton b, TileView tile) {
        if (client.getState() != DeckClient.State.CONNECTED) {
            if (!store.getHost().isEmpty()) {
                toast("Нет связи с ПК");
                client.reconnectNow();
            } else {
                openConnectDialog(null);
            }
            return;
        }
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

    private void toggleEditMode(boolean on) {
        editMode = on;
        btnEdit.setImageResource(editMode ? R.drawable.ic_check : R.drawable.ic_edit);
        btnEdit.setBackground(Ui.circleButtonBg(this, editMode));
        btnEdit.setImageTintList(ColorStateList.valueOf(editMode ? Ui.ON_ACCENT : Ui.TEXT));
        modeBanner.setVisibility(editMode ? View.VISIBLE : View.GONE);
        renderGrid();
    }

    private void openEditor(DeckButton b) {
        ButtonEditorDialog d = new ButtonEditorDialog(this, b, new ButtonEditorDialog.Listener() {
            @Override
            public void onSaved(DeckButton button) {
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
        switch (state) {
            case CONNECTED: {
                statusDot.setBackgroundResource(R.drawable.dot_online);
                statusText.setTextColor(Ui.ACCENT);
                String pc = detail != null ? detail : "";
                statusText.setText(pc.length() > 0 ? "Онлайн · " + pc : "Онлайн");
                if (pc.length() > 0) store.savePcName(pc);
                offlineBanner.setVisibility(View.GONE);
                authDialogShown = false;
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
                break;
            }
        }
    }

    @Override
    public void onProgramsChanged(List<DeckButton> programs) {
        serverButtons.clear();
        if (programs != null) serverButtons.addAll(programs);
        store.saveServerButtons(serverButtons);
        renderGrid();
    }

    @Override
    protected void onResume() {
        super.onResume();
        if (client != null && store != null && !store.getHost().isEmpty()
                && client.getState() == DeckClient.State.DISCONNECTED) {
            client.reconnectNow();
        }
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
        if (client != null) client.release();
        super.onDestroy();
    }

    private void toast(String msg) {
        Toast.makeText(getApplicationContext(), msg, Toast.LENGTH_SHORT).show();
    }
}
