package ru.pcdeck.app;

import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.util.Log;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.BufferedReader;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.net.InetSocketAddress;
import java.net.Socket;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.concurrent.Executors;
import java.util.concurrent.ScheduledExecutorService;
import java.util.concurrent.ScheduledFuture;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.atomic.AtomicInteger;

public class DeckClient {
    private static final String TAG = "PCDeckClient";
    private static final int CONNECT_TIMEOUT_MS = 4000;
    private static final int AUTH_TIMEOUT_MS = 5000;
    private static final int READ_TIMEOUT_MS = 20000;
    private static final int ACTION_TIMEOUT_MS = 8000;
    private static final int HEARTBEAT_PERIOD_MS = 4000;
    private static final int HEARTBEAT_DEAD_MS = 18000;

    public enum State { DISCONNECTED, CONNECTING, CONNECTED, AUTH_FAILED }

    public interface Listener {
        void onStateChanged(State state, String detail);
        void onProgramsChanged(List<DeckButton> programs);
        void onThemeChanged(String theme);
    }

    public interface ActionCallback {
        void onResult(boolean ok, String message, String error);

        default void onResult(boolean ok, String message, String error, JSONObject data) {
            onResult(ok, message, error);
        }
    }

    private static class Pending {
        ActionCallback callback;
        ScheduledFuture<?> timeout;
    }

    private static class Conn {
        final Socket socket;
        final OutputStream out;
        final int gen;

        Conn(Socket socket, OutputStream out, int gen) {
            this.socket = socket;
            this.out = out;
            this.gen = gen;
        }
    }

    private final Handler main = new Handler(Looper.getMainLooper());
    private final ScheduledExecutorService exec = Executors.newSingleThreadScheduledExecutor();
    private final AtomicInteger idGen = new AtomicInteger(1);
    private final Map<Integer, Pending> pending = new HashMap<>();
    private final Object connLock = new Object();

    private Listener listener;
    private String host = "";
    private String token = "";
    private String device = "";
    private int port = 8765;
    private volatile State state = State.DISCONNECTED;
    private volatile String detail = "";
    private volatile boolean released = false;
    private volatile boolean userWanted = false;
    private volatile int generation = 0;
    private volatile Conn conn;
    private Socket dialingSocket;
    private ScheduledFuture<?> heartbeat;
    private ScheduledFuture<?> reconnect;
    private volatile long lastPongAt = 0;
    private int retryDelayMs = 1000;

    public void setListener(Listener l) {
        listener = l;
    }

    public State getState() {
        return state;
    }

    public String getDetail() {
        return detail;
    }

    public boolean hasHost() {
        return host != null && !host.isEmpty();
    }

    public void connect(String host, int port, String token, String device) {
        if (released) return;
        this.host = host == null ? "" : host.trim();
        this.port = port > 0 && port <= 65535 ? port : 8765;
        this.token = token == null ? "" : token.trim();
        this.device = device == null ? "" : device;
        userWanted = true;
        retryDelayMs = 1000;
        bumpGeneration();
        if (this.host.isEmpty()) {
            state = State.DISCONNECTED;
            detail = "";
            notifyListener(State.DISCONNECTED, "");
            return;
        }
        state = State.CONNECTING;
        detail = "";
        notifyListener(State.CONNECTING, "");
        final int gen = generation;
        try {
            exec.execute(() -> dial(gen, false));
        } catch (Exception e) {
            Log.w(TAG, "exec rejected", e);
        }
    }

    public void reconnectNow() {
        if (released || host.isEmpty() || state != State.DISCONNECTED) return;
        retryDelayMs = 1000;
        bumpGeneration();
        state = State.CONNECTING;
        detail = "";
        notifyListener(State.CONNECTING, "");
        final int gen = generation;
        try {
            exec.execute(() -> dial(gen, false));
        } catch (Exception e) {
            Log.w(TAG, "exec rejected", e);
        }
    }

    public void disconnect() {
        userWanted = false;
        bumpGeneration();
        if (released) return;
        state = State.DISCONNECTED;
        detail = "";
        notifyListener(State.DISCONNECTED, "");
    }

    public void release() {
        released = true;
        userWanted = false;
        bumpGeneration();
        exec.shutdownNow();
    }

    public void sendAction(final String action, final JSONObject params, final ActionCallback cb) {
        if (state != State.CONNECTED) {
            if (cb != null) cb.onResult(false, null, "Нет связи с ПК");
            return;
        }
        final Conn c = conn;
        if (c == null) {
            if (cb != null) cb.onResult(false, null, "Нет связи с ПК");
            return;
        }
        final int id = idGen.getAndIncrement();
        final JSONObject msg = new JSONObject();
        try {
            msg.put("type", "action");
            msg.put("id", id);
            msg.put("action", action);
            msg.put("params", params != null ? params : new JSONObject());
        } catch (Exception e) {
            if (cb != null) cb.onResult(false, null, "Ошибка формирования команды");
            return;
        }
        final Pending p = new Pending();
        p.callback = cb;
        pending.put(id, p);
        try {
            p.timeout = exec.schedule(new Runnable() {
                @Override
                public void run() {
                    main.post(new Runnable() {
                        @Override
                        public void run() {
                            if (c.gen != generation) return;
                            Pending cur = pending.remove(id);
                            if (cur != null && cur.callback != null) {
                                cur.callback.onResult(false, null, "ПК не ответил вовремя");
                            }
                        }
                    });
                }
            }, ACTION_TIMEOUT_MS, TimeUnit.MILLISECONDS);
            exec.execute(new Runnable() {
                @Override
                public void run() {
                    try {
                        byte[] data = (msg.toString() + "\n").getBytes(StandardCharsets.UTF_8);
                        c.out.write(data);
                        c.out.flush();
                    } catch (Exception e) {
                        main.post(new Runnable() {
                            @Override
                            public void run() {
                                if (c.gen != generation) return;
                                Pending cur = pending.remove(id);
                                if (cur != null) {
                                    if (cur.timeout != null) cur.timeout.cancel(false);
                                    if (cur.callback != null) cur.callback.onResult(false, null, "Не удалось отправить команду");
                                }
                            }
                        });
                    }
                }
            });
        } catch (Exception e) {
            pending.remove(id);
            if (cb != null) cb.onResult(false, null, "Не удалось отправить команду");
        }
    }

    public void sendEditButton(final DeckButton button, final ActionCallback cb) {
        if (button == null || button.id == null || button.id.isEmpty()) {
            if (cb != null) cb.onResult(false, null, "Кнопка не найдена");
            return;
        }
        if (state != State.CONNECTED) {
            if (cb != null) cb.onResult(false, null, "Нет связи с ПК");
            return;
        }
        final Conn c = conn;
        if (c == null) {
            if (cb != null) cb.onResult(false, null, "Нет связи с ПК");
            return;
        }
        final int id = idGen.getAndIncrement();
        final JSONObject msg = new JSONObject();
        try {
            msg.put("type", "editButton");
            msg.put("id", id);
            msg.put("buttonId", button.id);
            msg.put("label", button.label == null ? "" : button.label);
            msg.put("icon", button.icon == null ? "" : button.icon);
            msg.put("color", button.color);
        } catch (Exception e) {
            if (cb != null) cb.onResult(false, null, "Ошибка формирования команды");
            return;
        }
        final Pending p = new Pending();
        p.callback = cb;
        pending.put(id, p);
        try {
            p.timeout = exec.schedule(new Runnable() {
                @Override
                public void run() {
                    main.post(new Runnable() {
                        @Override
                        public void run() {
                            if (c.gen != generation) return;
                            Pending cur = pending.remove(id);
                            if (cur != null && cur.callback != null) {
                                cur.callback.onResult(false, null, "ПК не ответил вовремя");
                            }
                        }
                    });
                }
            }, ACTION_TIMEOUT_MS, TimeUnit.MILLISECONDS);
            exec.execute(new Runnable() {
                @Override
                public void run() {
                    try {
                        byte[] data = (msg.toString() + "\n").getBytes(StandardCharsets.UTF_8);
                        c.out.write(data);
                        c.out.flush();
                    } catch (Exception e) {
                        main.post(new Runnable() {
                            @Override
                            public void run() {
                                if (c.gen != generation) return;
                                Pending cur = pending.remove(id);
                                if (cur != null) {
                                    if (cur.timeout != null) cur.timeout.cancel(false);
                                    if (cur.callback != null) cur.callback.onResult(false, null, "Не удалось отправить команду");
                                }
                            }
                        });
                    }
                }
            });
        } catch (Exception e) {
            pending.remove(id);
            if (cb != null) cb.onResult(false, null, "Не удалось отправить команду");
        }
    }

    public void sendTheme(final String theme, final ActionCallback cb) {
        if (theme == null || theme.isEmpty()) {
            if (cb != null) cb.onResult(true, null, null);
            return;
        }
        final Conn c = conn;
        if (state != State.CONNECTED || c == null) {
            if (cb != null) cb.onResult(false, null, "Нет связи с ПК");
            return;
        }
        final JSONObject msg = new JSONObject();
        try {
            msg.put("type", "theme");
            msg.put("theme", theme);
        } catch (Exception e) {
            if (cb != null) cb.onResult(false, null, "Ошибка формирования команды");
            return;
        }
        try {
            exec.execute(new Runnable() {
                @Override
                public void run() {
                    boolean sent = false;
                    try {
                        byte[] data = (msg.toString() + "\n").getBytes(StandardCharsets.UTF_8);
                        c.out.write(data);
                        c.out.flush();
                        sent = true;
                    } catch (Exception ignored) {
                    }
                    final boolean ok = sent;
                    main.post(new Runnable() {
                        @Override
                        public void run() {
                            if (cb != null) cb.onResult(ok, null, ok ? null : "Не удалось отправить команду");
                        }
                    });
                }
            });
        } catch (Exception e) {
            if (cb != null) cb.onResult(false, null, "Не удалось отправить команду");
        }
    }

    private void notifyListener(State s, String d) {
        if (listener != null) listener.onStateChanged(s, d);
    }

    private void bumpGeneration() {
        generation++;
        cancelReconnectOnMain();
        cancelHeartbeatOnMain();
        failPending("Соединение закрыто");
        Conn c;
        Socket d;
        synchronized (connLock) {
            c = conn;
            conn = null;
            d = dialingSocket;
            dialingSocket = null;
        }
        if (c != null) closeQuietly(c.socket);
        if (d != null) closeQuietly(d);
    }

    private void failPending(String reason) {
        if (pending.isEmpty()) return;
        List<Pending> list = new ArrayList<>(pending.values());
        pending.clear();
        for (Pending p : list) {
            if (p.timeout != null) p.timeout.cancel(false);
            if (p.callback != null) p.callback.onResult(false, null, reason);
        }
    }

    private void cancelReconnectOnMain() {
        if (reconnect != null) {
            reconnect.cancel(false);
            reconnect = null;
        }
    }

    private void cancelHeartbeatOnMain() {
        if (heartbeat != null) {
            heartbeat.cancel(false);
            heartbeat = null;
        }
    }

    private void dial(final int gen, final boolean silent) {
        if (released || gen != generation || !userWanted || host.isEmpty()) return;
        final Socket s = new Socket();
        final String useHost = host;
        final int usePort = port;
        final String useToken = token;
        final String useDevice = device;
        synchronized (connLock) {
            if (released || gen != generation) return;
            dialingSocket = s;
        }
        try {
            s.connect(new InetSocketAddress(useHost, usePort), CONNECT_TIMEOUT_MS);
            s.setTcpNoDelay(true);
            s.setSoTimeout(AUTH_TIMEOUT_MS);
            s.setKeepAlive(true);
            OutputStream os = s.getOutputStream();
            JSONObject auth = new JSONObject();
            auth.put("type", "auth");
            auth.put("token", useToken);
            auth.put("device", useDevice);
            auth.put("v", 1);
            os.write((auth.toString() + "\n").getBytes(StandardCharsets.UTF_8));
            os.flush();
            BufferedReader reader = new BufferedReader(new InputStreamReader(s.getInputStream(), StandardCharsets.UTF_8), 4096);
            String line = reader.readLine();
            if (line == null) throw new java.io.IOException("Сервер закрыл соединение");
            JSONObject resp = new JSONObject(line);
            boolean ok = "auth".equals(resp.optString("type")) && resp.optBoolean("ok", false);
            if (!ok) {
                String err = resp.optString("error", "Неверный код подключения");
                closeQuietly(s);
                clearDialingSocket(s);
                main.post(() -> onAuthFailed(gen, err));
                return;
            }
            String pc = resp.optString("pc", "");
            String theme = resp.optString("theme", "");
            final List<DeckButton> programs = parsePrograms(resp);
            final Conn c = new Conn(s, os, gen);
            boolean install;
            synchronized (connLock) {
                if (dialingSocket == s) dialingSocket = null;
                install = !released && gen == generation;
                if (install) conn = c;
            }
            if (!install) {
                closeQuietly(s);
                return;
            }
            s.setSoTimeout(READ_TIMEOUT_MS);
            Thread t = new Thread(() -> readLoop(c, reader), "pcdeck-reader");
            t.setDaemon(true);
            t.start();
            main.post(() -> onConnected(gen, c, pc, programs, theme));
        } catch (Exception e) {
            Log.d(TAG, "dial failed: " + e);
            closeQuietly(s);
            clearDialingSocket(s);
            main.post(() -> onDialFailed(gen, silent));
        }
    }

    private void clearDialingSocket(Socket s) {
        synchronized (connLock) {
            if (dialingSocket == s) dialingSocket = null;
        }
    }

    private void readLoop(Conn c, BufferedReader reader) {
        try {
            String line;
            while ((line = reader.readLine()) != null) {
                final String ln = line;
                main.post(() -> handleLine(c, ln));
            }
        } catch (Exception ignored) {
        } finally {
            main.post(() -> onConnectionLost(c));
        }
    }

    private void handleLine(Conn c, String line) {
        if (c.gen != generation || conn != c) return;
        lastPongAt = SystemClock.elapsedRealtime();
        JSONObject o;
        try {
            o = new JSONObject(line);
        } catch (Exception e) {
            return;
        }
        String type = o.optString("type", "");
        if ("result".equals(type)) {
            int id = o.optInt("id", -1);
            Pending p = pending.remove(id);
            if (p == null) return;
            if (p.timeout != null) p.timeout.cancel(false);
            if (p.callback != null) {
                boolean ok = o.optBoolean("ok", false);
                if (ok) p.callback.onResult(true, o.optString("message", ""), null, o);
                else p.callback.onResult(false, null, o.optString("error", "Ошибка выполнения"), o);
            }
        } else if ("programs".equals(type)) {
            final List<DeckButton> programs = parsePrograms(o);
            if (programs != null && listener != null) listener.onProgramsChanged(programs);
        } else if ("theme".equals(type)) {
            String theme = o.optString("theme", "");
            if (theme.length() > 0 && listener != null) listener.onThemeChanged(theme);
        }
    }

    private static List<DeckButton> parsePrograms(JSONObject o) {
        if (o == null) return null;
        JSONArray arr = o.optJSONArray("programs");
        if (arr == null) return null;
        List<DeckButton> list = new ArrayList<>();
        for (int i = 0; i < arr.length(); i++) {
            JSONObject b = arr.optJSONObject(i);
            if (b == null) continue;
            try {
                list.add(DeckButton.fromJson(b));
            } catch (Exception ignored) {
            }
        }
        return list;
    }

    private void startHeartbeat(final Conn c) {
        cancelHeartbeatOnMain();
        lastPongAt = SystemClock.elapsedRealtime();
        try {
            heartbeat = exec.scheduleAtFixedRate(new Runnable() {
                @Override
                public void run() {
                    if (released || c.gen != generation || conn != c) return;
                    if (SystemClock.elapsedRealtime() - lastPongAt > HEARTBEAT_DEAD_MS) {
                        closeQuietly(c.socket);
                        return;
                    }
                    try {
                        c.out.write("{\"type\":\"ping\"}\n".getBytes(StandardCharsets.UTF_8));
                        c.out.flush();
                    } catch (Exception e) {
                        closeQuietly(c.socket);
                    }
                }
            }, HEARTBEAT_PERIOD_MS, HEARTBEAT_PERIOD_MS, TimeUnit.MILLISECONDS);
        } catch (Exception e) {
            Log.w(TAG, "heartbeat schedule failed", e);
        }
    }

    private void scheduleRetry(final int gen) {
        if (released || !userWanted || gen != generation) return;
        int delay = retryDelayMs;
        retryDelayMs = Math.min(retryDelayMs * 2, 8000);
        cancelReconnectOnMain();
        try {
            reconnect = exec.schedule(() -> dial(gen, true), delay, TimeUnit.MILLISECONDS);
        } catch (Exception e) {
            Log.w(TAG, "retry schedule failed", e);
        }
    }

    private void onConnected(int gen, Conn c, String pc, List<DeckButton> programs, String theme) {
        if (gen != generation || conn != c) {
            closeQuietly(c.socket);
            return;
        }
        retryDelayMs = 1000;
        state = State.CONNECTED;
        detail = pc;
        if (theme != null && theme.length() > 0 && listener != null) listener.onThemeChanged(theme);
        if (programs != null && listener != null) listener.onProgramsChanged(programs);
        notifyListener(State.CONNECTED, pc);
        startHeartbeat(c);
    }

    private void onAuthFailed(int gen, String err) {
        if (gen != generation) return;
        userWanted = false;
        cancelReconnectOnMain();
        state = State.AUTH_FAILED;
        detail = err;
        notifyListener(State.AUTH_FAILED, err);
    }

    private void onDialFailed(int gen, boolean silent) {
        if (gen != generation || !userWanted) return;
        if (!silent) {
            state = State.DISCONNECTED;
            detail = "Нет связи";
            notifyListener(State.DISCONNECTED, detail);
        }
        scheduleRetry(gen);
    }

    private void onConnectionLost(Conn c) {
        if (c.gen != generation || conn != c) return;
        synchronized (connLock) {
            if (conn == c) conn = null;
        }
        closeQuietly(c.socket);
        cancelHeartbeatOnMain();
        failPending("Связь с ПК потеряна");
        if (!userWanted || released) return;
        state = State.DISCONNECTED;
        detail = "Связь с ПК потеряна";
        notifyListener(State.DISCONNECTED, detail);
        scheduleRetry(generation);
    }

    private static void closeQuietly(Socket s) {
        try {
            if (s != null) s.close();
        } catch (Exception ignored) {
        }
    }
}
