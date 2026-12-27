package ru.pcdeck.app;

import android.content.Context;
import android.os.Bundle;
import android.text.Editable;
import android.text.TextUtils;
import android.text.TextWatcher;
import android.view.View;
import android.view.inputmethod.EditorInfo;
import android.view.inputmethod.InputMethodManager;
import android.widget.EditText;
import android.widget.ProgressBar;
import android.widget.TextView;

import java.util.List;

public class ConnectionDialog extends SheetDialog {
    public interface OnConnectListener {
        void onConnect(String host, int port, String token);
    }

    private final String initHost;
    private final int initPort;
    private final String initToken;
    private final String initError;
    private final OnConnectListener listener;

    private EditText etHost;
    private EditText etPort;
    private EditText etCode;
    private DotMatrixView codeMatrix;
    private TextView scanStatus;
    private TextView connectError;
    private TextView btnScan;
    private ProgressBar scanProgress;
    private boolean scanning = false;

    public ConnectionDialog(Context c, String host, int port, String token, String error, OnConnectListener l) {
        super(c, 0.82f);
        this.initHost = host;
        this.initPort = port;
        this.initToken = token;
        this.initError = error;
        this.listener = l;
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.dialog_connect);

        etHost = findViewById(R.id.etHost);
        etPort = findViewById(R.id.etPort);
        etCode = findViewById(R.id.etCode);
        codeMatrix = findViewById(R.id.codeMatrix);
        scanStatus = findViewById(R.id.scanStatus);
        connectError = findViewById(R.id.connectError);
        btnScan = findViewById(R.id.btnScan);
        scanProgress = findViewById(R.id.scanProgress);
        View btnClose = findViewById(R.id.btnClose);
        View btnCancel = findViewById(R.id.btnCancel);
        View btnConnect = findViewById(R.id.btnConnect);
        btnClose.setBackground(Ui.smallIconButtonBg(getContext()));
        connectError.setBackground(Ui.formErrorBg(getContext()));
        btnScan.setBackground(Ui.buttonBg(getContext(), Ui.BTN_OUTLINE));
        btnCancel.setBackground(Ui.buttonBg(getContext(), Ui.BTN_GHOST));
        btnConnect.setBackground(Ui.buttonBg(getContext(), Ui.BTN_ACCENT));
        etHost.setBackground(Ui.inputBg(getContext()));
        etPort.setBackground(Ui.inputBg(getContext()));
        etCode.setBackground(Ui.inputBg(getContext()));

        if (!TextUtils.isEmpty(initHost)) etHost.setText(initHost);
        etPort.setText(String.valueOf(initPort > 0 ? initPort : 8765));
        if (!TextUtils.isEmpty(initToken)) etCode.setText(initToken);
        if (!TextUtils.isEmpty(initError)) showError(initError);
        codeMatrix.setCode(etCode.getText().toString());
        etCode.addTextChangedListener(new TextWatcher() {
            @Override
            public void beforeTextChanged(CharSequence s, int start, int count, int after) {
            }

            @Override
            public void onTextChanged(CharSequence s, int start, int before, int count) {
            }

            @Override
            public void afterTextChanged(Editable s) {
                codeMatrix.setCode(s == null ? "" : s.toString());
            }
        });

        btnScan.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                startScan();
            }
        });
        btnConnect.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                submit();
            }
        });
        btnCancel.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                dismiss();
            }
        });
        btnClose.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                dismiss();
            }
        });
        etCode.setOnEditorActionListener(new TextView.OnEditorActionListener() {
            @Override
            public boolean onEditorAction(TextView v, int actionId, android.view.KeyEvent event) {
                if (actionId == EditorInfo.IME_ACTION_DONE || actionId == EditorInfo.IME_ACTION_GO
                        || actionId == EditorInfo.IME_ACTION_SEND) {
                    submit();
                    return true;
                }
                return false;
            }
        });

        applyHeight();
    }

    private void startScan() {
        if (scanning) return;
        scanning = true;
        hideKeyboard();
        btnScan.setEnabled(false);
        btnScan.setAlpha(0.55f);
        scanProgress.setVisibility(View.VISIBLE);
        scanStatus.setTextColor(Ui.TEXT_SECONDARY);
        scanStatus.setText("Ищем PC Deck в сети…");
        Discovery.discover(getContext(), new Discovery.Callback() {
            @Override
            public void onFinished(List<Discovery.Pc> results) {
                scanning = false;
                if (!isShowing()) return;
                btnScan.setEnabled(true);
                btnScan.setAlpha(1f);
                scanProgress.setVisibility(View.GONE);
                if (results == null || results.isEmpty()) {
                    scanStatus.setTextColor(Ui.AMBER);
                    scanStatus.setText("ПК не найден. Проверьте, что телефон и ПК в одной сети Wi-Fi и сервер запущен.");
                    return;
                }
                Discovery.Pc first = results.get(0);
                etHost.setText(first.host);
                etPort.setText(String.valueOf(first.port));
                scanStatus.setTextColor(Ui.ACCENT);
                if (results.size() == 1) {
                    scanStatus.setText("Найден: " + first.name);
                } else {
                    scanStatus.setText("Найдено ПК: " + results.size() + ", выбран «" + first.name + "»");
                }
                showError(null);
            }
        });
    }

    private void submit() {
        String host = etHost.getText().toString().trim();
        String portStr = etPort.getText().toString().trim();
        String token = etCode.getText().toString().trim();
        int port = 8765;
        if (host.length() == 0) {
            showError("Укажите IP-адрес компьютера или нажмите «Найти ПК».");
            return;
        }
        if (portStr.length() > 0) {
            try {
                port = Integer.parseInt(portStr);
            } catch (Exception e) {
                port = -1;
            }
            if (port < 1 || port > 65535) {
                showError("Порт должен быть числом от 1 до 65535 (по умолчанию 8765).");
                return;
            }
        }
        if (token.length() < 4) {
            showError("Введите код подключения из окна программы на компьютере.");
            return;
        }
        showError(null);
        hideKeyboard();
        listener.onConnect(host, port, token);
        dismiss();
    }

    private void showError(String msg) {
        if (connectError == null) return;
        if (msg == null || msg.length() == 0) {
            connectError.setVisibility(View.GONE);
        } else {
            connectError.setText(msg);
            connectError.setVisibility(View.VISIBLE);
        }
    }

    private void hideKeyboard() {
        try {
            InputMethodManager imm = (InputMethodManager) getContext().getSystemService(Context.INPUT_METHOD_SERVICE);
            View f = getCurrentFocus();
            if (imm != null && f != null) imm.hideSoftInputFromWindow(f.getWindowToken(), 0);
        } catch (Exception ignored) {
        }
    }
}
