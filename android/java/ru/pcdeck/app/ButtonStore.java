package ru.pcdeck.app;

import android.content.Context;
import android.content.SharedPreferences;

import org.json.JSONArray;
import org.json.JSONObject;

import java.util.ArrayList;
import java.util.List;

public class ButtonStore {
    private static final String PREFS = "pcdeck";
    private static final String KEY_HOST = "host";
    private static final String KEY_PORT = "port";
    private static final String KEY_TOKEN = "token";
    private static final String KEY_PC_NAME = "pc_name";
    private static final String KEY_BUTTONS = "buttons";
    private static final String KEY_SERVER_BUTTONS = "server_buttons";
    private static final String KEY_TILE_ORDER = "tile_order";
    private static final String KEY_THEME = "theme";
    private static final String KEY_VOL_MIGRATED = "volume_migrated";
    private static final String KEY_VOL_LEVEL = "vol_level";
    private static final String KEY_VOL_MUTED = "vol_muted";
    private static final int DEFAULT_PORT = 8765;

    private final SharedPreferences prefs;

    public ButtonStore(Context ctx) {
        prefs = ctx.getApplicationContext().getSharedPreferences(PREFS, Context.MODE_PRIVATE);
    }

    public String getHost() {
        return prefs.getString(KEY_HOST, "");
    }

    public int getPort() {
        return prefs.getInt(KEY_PORT, DEFAULT_PORT);
    }

    public String getToken() {
        return prefs.getString(KEY_TOKEN, "");
    }

    public String getPcName() {
        return prefs.getString(KEY_PC_NAME, "");
    }

    public void saveConnection(String host, int port, String token) {
        prefs.edit()
                .putString(KEY_HOST, host)
                .putInt(KEY_PORT, port)
                .putString(KEY_TOKEN, token)
                .apply();
    }

    public void savePcName(String name) {
        prefs.edit().putString(KEY_PC_NAME, name != null ? name : "").apply();
    }

    public String getTheme() {
        return prefs.getString(KEY_THEME, "");
    }

    public void saveTheme(String id) {
        prefs.edit().putString(KEY_THEME, id != null ? id : "").apply();
    }

    public int getVolumeLevel() {
        return prefs.getInt(KEY_VOL_LEVEL, -1);
    }

    public boolean getVolumeMuted() {
        return prefs.getBoolean(KEY_VOL_MUTED, false);
    }

    public void saveVolumeState(int level, boolean muted) {
        prefs.edit()
                .putInt(KEY_VOL_LEVEL, level)
                .putBoolean(KEY_VOL_MUTED, muted)
                .apply();
    }

    public List<DeckButton> loadButtons() {
        String json = prefs.getString(KEY_BUTTONS, null);
        if (json == null) {
            List<DeckButton> defaults = createDefaults();
            saveButtons(defaults);
            prefs.edit().putBoolean(KEY_VOL_MIGRATED, true).apply();
            return defaults;
        }
        List<DeckButton> parsed = DeckButton.fromListJson(json);
        if (parsed == null) return createDefaults();
        List<DeckButton> cleaned = new ArrayList<>();
        List<String> removedIds = new ArrayList<>();
        for (DeckButton b : parsed) {
            if (isRemovedButton(b)) {
                if (b.id != null && !b.id.isEmpty() && !removedIds.contains(b.id)) removedIds.add(b.id);
                continue;
            }
            cleaned.add(b);
        }
        boolean removed = cleaned.size() != parsed.size();
        if (!prefs.getBoolean(KEY_VOL_MIGRATED, false)) {
            List<DeckButton> migrated = migrateVolumeButtons(cleaned);
            saveButtons(migrated);
            prefs.edit().putBoolean(KEY_VOL_MIGRATED, true).apply();
            removeOrderIds(removedIds);
            return migrated;
        }
        if (removed) saveButtons(cleaned);
        removeOrderIds(removedIds);
        return cleaned;
    }

    public static boolean isRemovedButton(DeckButton b) {
        if (b == null) return false;
        String action = b.action != null ? b.action.trim() : "";
        String spec = b.specId != null ? b.specId.trim() : "";
        return "monitor_off".equalsIgnoreCase(action) || "monitor_off".equalsIgnoreCase(spec);
    }

    private void removeOrderIds(List<String> removedIds) {
        if (removedIds.isEmpty()) return;
        List<String> order = loadOrder();
        List<String> kept = new ArrayList<>();
        for (String id : order) {
            if (!removedIds.contains(id)) kept.add(id);
        }
        if (kept.size() != order.size()) saveOrder(kept);
    }

    private static boolean isOldVolumeButton(DeckButton b) {
        if (b == null) return false;
        if ("media_volume_up".equals(b.specId) || "media_volume_down".equals(b.specId)) return true;
        if ("media".equals(b.action) && b.params != null) {
            String cmd = b.params.optString("command", "");
            return "volume_up".equals(cmd) || "volume_down".equals(cmd);
        }
        return false;
    }

    private static List<DeckButton> migrateVolumeButtons(List<DeckButton> list) {
        List<DeckButton> out = new ArrayList<>();
        DeckButton firstOld = null;
        int insertAt = -1;
        boolean hasVolume = false;
        for (DeckButton b : list) {
            if (b == null) continue;
            if (isOldVolumeButton(b)) {
                if (firstOld == null) {
                    firstOld = b;
                    insertAt = out.size();
                }
                continue;
            }
            if (ActionCatalog.isVolumeButton(b)) hasVolume = true;
            out.add(b);
        }
        if (firstOld != null && !hasVolume) {
            DeckButton vol = newVolumeButton();
            if (firstOld.id != null && !firstOld.id.isEmpty()) vol.id = firstOld.id;
            vol.color = firstOld.color;
            out.add(insertAt, vol);
        } else if (!hasVolume) {
            out.add(newVolumeButton());
        }
        return out;
    }

    private static DeckButton newVolumeButton() {
        return new DeckButton("Громкость", "🔊", 0xFF14B8A6, "volume", "volume", new JSONObject());
    }

    public void saveButtons(List<DeckButton> buttons) {
        prefs.edit().putString(KEY_BUTTONS, DeckButton.toListJson(buttons)).apply();
    }

    public List<DeckButton> loadServerButtons() {
        String json = prefs.getString(KEY_SERVER_BUTTONS, null);
        if (json == null) return new ArrayList<>();
        List<DeckButton> parsed = DeckButton.fromListJson(json);
        if (parsed == null) return new ArrayList<>();
        List<DeckButton> filtered = new ArrayList<>();
        for (DeckButton b : parsed) {
            if (b != null && !isRemovedButton(b)) filtered.add(b);
        }
        return filtered;
    }

    public void saveServerButtons(List<DeckButton> buttons) {
        prefs.edit().putString(KEY_SERVER_BUTTONS, DeckButton.toListJson(buttons)).apply();
    }

    public List<String> loadOrder() {
        List<String> order = new ArrayList<>();
        String json = prefs.getString(KEY_TILE_ORDER, null);
        if (json == null) return order;
        try {
            JSONArray arr = new JSONArray(json);
            for (int i = 0; i < arr.length(); i++) {
                Object v = arr.opt(i);
                if (v instanceof String && !((String) v).isEmpty()) order.add((String) v);
            }
        } catch (Exception ignored) {
        }
        return order;
    }

    public void saveOrder(List<String> order) {
        JSONArray arr = new JSONArray();
        if (order != null) {
            for (String id : order) {
                if (id != null) arr.put(id);
            }
        }
        prefs.edit().putString(KEY_TILE_ORDER, arr.toString()).apply();
    }

    public static List<DeckButton> createDefaults() {
        List<DeckButton> list = new ArrayList<>();
        list.add(new DeckButton("Микрофон", "🎙️", 0xFF5865F2, "discord_mute", "discord_mute", new JSONObject()));
        list.add(new DeckButton("Звук Discord", "🎧", 0xFF6366F1, "discord_deafen", "discord_deafen", new JSONObject()));
        list.add(new DeckButton("Discord", "💬", 0xFF7C3AED, "discord_focus", "discord_focus", new JSONObject()));
        list.add(new DeckButton("Свернуть окно", "➖", 0xFF64748B, "window_minimize", "window_minimize", new JSONObject()));
        list.add(new DeckButton("Размер окна", "🔲", 0xFF06B6D4, "window_maximize", "window_maximize", new JSONObject()));
        list.add(new DeckButton("Закрыть окно", "❌", 0xFFEF4444, "window_close", "window_close", new JSONObject()));
        list.add(new DeckButton("Рабочий стол", "🖥️", 0xFF3B82F6, "show_desktop", "show_desktop", new JSONObject()));
        list.add(new DeckButton("Alt+Tab", "🔄", 0xFF8B5CF6, "task_switch", "task_switch", new JSONObject()));
        JSONObject play = new JSONObject();
        try { play.put("command", "play_pause"); } catch (Exception ignored) {}
        list.add(new DeckButton("Play / Пауза", "⏯️", 0xFF10B981, "media_play_pause", "media", play));
        list.add(newVolumeButton());
        list.add(new DeckButton("Блокировка", "🔒", 0xFFF59E0B, "lock", "lock", new JSONObject()));
        list.add(new DeckButton("Проводник", "📁", 0xFFF97316, "explorer", "explorer", new JSONObject()));
        JSONObject calc = new JSONObject();
        try {
            calc.put("target", "calc.exe");
        } catch (Exception ignored) {}
        list.add(new DeckButton("Калькулятор", "🧮", 0xFFEC4899, "run", "run", calc));
        return list;
    }
}
