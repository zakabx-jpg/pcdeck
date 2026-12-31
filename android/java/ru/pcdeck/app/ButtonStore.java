package ru.pcdeck.app;

import android.content.Context;
import android.content.SharedPreferences;

import org.json.JSONArray;
import org.json.JSONObject;

import java.util.ArrayList;
import java.util.List;
import java.util.UUID;

public class ButtonStore {
    private static final String PREFS = "pcdeck";
    private static final String KEY_HOST = "host";
    private static final String KEY_PORT = "port";
    private static final String KEY_TOKEN = "token";
    private static final String KEY_PC_NAME = "pc_name";
    private static final String KEY_BUTTONS = "buttons";
    private static final String KEY_PROFILES = "profiles";
    private static final String KEY_SERVER_BUTTONS = "server_buttons";
    private static final String KEY_TILE_ORDER = "tile_order";
    private static final String KEY_THEME = "theme";
    private static final String KEY_TILE_SIZE = "tile_size";
    private static final String KEY_VOL_MIGRATED = "volume_migrated";
    private static final String KEY_VOL_LEVEL = "vol_level";
    private static final String KEY_VOL_MUTED = "vol_muted";
    private static final int DEFAULT_PORT = 8765;
    private static final String DEFAULT_PROFILE_NAME = "Основной";

    public static final int TILE_SIZE_SMALL = 0;
    public static final int TILE_SIZE_MEDIUM = 1;
    public static final int TILE_SIZE_LARGE = 2;
    public static final int TILE_SIZE_DEFAULT = TILE_SIZE_MEDIUM;

    public static int normalizeTileSize(int size) {
        return Math.max(TILE_SIZE_SMALL, Math.min(TILE_SIZE_LARGE, size));
    }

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

    public int getTileSize() {
        return normalizeTileSize(prefs.getInt(KEY_TILE_SIZE, TILE_SIZE_DEFAULT));
    }

    public void saveTileSize(int size) {
        prefs.edit().putInt(KEY_TILE_SIZE, normalizeTileSize(size)).apply();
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

    private static class ProfileState {
        String active = "";
        List<DeckProfile> profiles = new ArrayList<>();
    }

    private ProfileState loadState() {
        String raw = prefs.getString(KEY_PROFILES, null);
        if (raw != null) {
            ProfileState parsed = parseState(raw);
            if (parsed != null && !parsed.profiles.isEmpty()) return parsed;
        }
        return migrateLegacyState();
    }

    private ProfileState parseState(String raw) {
        try {
            JSONObject root = new JSONObject(raw);
            JSONArray arr = root.optJSONArray("profiles");
            if (arr == null) return null;
            List<DeckProfile> profiles = new ArrayList<>();
            List<String> ids = new ArrayList<>();
            for (int i = 0; i < arr.length(); i++) {
                JSONObject po = arr.optJSONObject(i);
                if (po == null) continue;
                DeckProfile p = DeckProfile.fromJson(po);
                while (ids.contains(p.id)) p.id = UUID.randomUUID().toString();
                ids.add(p.id);
                List<DeckButton> cleaned = new ArrayList<>();
                List<String> removedIds = new ArrayList<>();
                for (DeckButton b : p.buttons) {
                    if (b == null) continue;
                    if (isRemovedButton(b)) {
                        if (b.id != null && !b.id.isEmpty() && !removedIds.contains(b.id)) removedIds.add(b.id);
                        continue;
                    }
                    cleaned.add(b);
                }
                p.buttons = cleaned;
                if (!removedIds.isEmpty()) p.order.removeAll(removedIds);
                profiles.add(p);
            }
            if (profiles.isEmpty()) return null;
            ProfileState st = new ProfileState();
            st.profiles = profiles;
            st.active = root.optString("active", "");
            if (findById(st.profiles, st.active) == null) st.active = st.profiles.get(0).id;
            return st;
        } catch (Exception e) {
            return null;
        }
    }

    private ProfileState migrateLegacyState() {
        List<DeckButton> legacyButtons = loadLegacyButtons();
        List<String> legacyOrder = loadLegacyOrder();
        DeckProfile def = new DeckProfile(UUID.randomUUID().toString(), DEFAULT_PROFILE_NAME);
        def.buttons.addAll(legacyButtons);
        def.order.addAll(legacyOrder);
        ProfileState st = new ProfileState();
        st.profiles.add(def);
        st.active = def.id;
        saveState(st);
        return st;
    }

    private void saveState(ProfileState st) {
        JSONObject root = new JSONObject();
        try {
            root.put("active", st.active);
            JSONArray arr = new JSONArray();
            for (DeckProfile p : st.profiles) arr.put(p.toJson());
            root.put("profiles", arr);
        } catch (Exception ignored) {
        }
        prefs.edit().putString(KEY_PROFILES, root.toString()).apply();
    }

    private static DeckProfile findById(List<DeckProfile> profiles, String id) {
        if (id == null) return null;
        for (DeckProfile p : profiles) {
            if (id.equals(p.id)) return p;
        }
        return null;
    }

    public List<DeckProfile> loadProfiles() {
        return loadState().profiles;
    }

    public String getActiveProfileId() {
        return loadState().active;
    }

    public DeckProfile getActiveProfile() {
        ProfileState st = loadState();
        DeckProfile p = findById(st.profiles, st.active);
        return p != null ? p : st.profiles.get(0);
    }

    public List<DeckButton> loadButtons() {
        DeckProfile p = getActiveProfile();
        List<DeckButton> out = new ArrayList<>();
        if (p != null) out.addAll(p.buttons);
        return out;
    }

    public String suggestProfileName() {
        List<DeckProfile> profiles = loadState().profiles;
        for (int n = 1; n < 100000; n++) {
            String candidate = "Профиль " + n;
            boolean used = false;
            for (DeckProfile p : profiles) {
                if (candidate.equalsIgnoreCase(p.name)) {
                    used = true;
                    break;
                }
            }
            if (!used) return candidate;
        }
        return "Профиль";
    }

    public boolean isProfileNameTaken(String name, String exceptId) {
        String target = DeckProfile.sanitizeName(name);
        if (target.isEmpty()) return false;
        for (DeckProfile p : loadState().profiles) {
            if (p.id == null || exceptId == null || !p.id.equals(exceptId)) {
                if (target.equalsIgnoreCase(p.name)) return true;
            }
        }
        return false;
    }

    public void setActiveProfile(String id) {
        ProfileState st = loadState();
        if (findById(st.profiles, id) == null) return;
        st.active = id;
        saveState(st);
    }

    public DeckProfile createProfile(String name, boolean copyCurrent) {
        ProfileState st = loadState();
        DeckProfile current = findById(st.profiles, st.active);
        String clean = DeckProfile.sanitizeName(name);
        if (clean.isEmpty()) clean = suggestProfileName();
        DeckProfile p = new DeckProfile(UUID.randomUUID().toString(), clean);
        if (copyCurrent && current != null) {
            for (DeckButton b : current.buttons) {
                DeckButton copy = DeckProfile.copyButton(b);
                if (copy != null) p.buttons.add(copy);
            }
            p.order.addAll(current.order);
        }
        st.profiles.add(p);
        st.active = p.id;
        saveState(st);
        return p;
    }

    public boolean renameProfile(String id, String name) {
        ProfileState st = loadState();
        DeckProfile p = findById(st.profiles, id);
        String clean = DeckProfile.sanitizeName(name);
        if (p == null || clean.isEmpty()) return false;
        p.name = clean;
        saveState(st);
        return true;
    }

    public boolean deleteProfile(String id) {
        ProfileState st = loadState();
        if (st.profiles.size() <= 1) return false;
        int idx = -1;
        for (int i = 0; i < st.profiles.size(); i++) {
            if (st.profiles.get(i).id != null && st.profiles.get(i).id.equals(id)) {
                idx = i;
                break;
            }
        }
        if (idx < 0) return false;
        st.profiles.remove(idx);
        if (findById(st.profiles, st.active) == null) {
            int next = Math.min(idx, st.profiles.size() - 1);
            st.active = st.profiles.get(next).id;
        }
        saveState(st);
        return true;
    }

    private List<DeckButton> loadLegacyButtons() {
        String json = prefs.getString(KEY_BUTTONS, null);
        if (json == null) {
            List<DeckButton> defaults = createDefaults();
            saveLegacyButtons(defaults);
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
            saveLegacyButtons(migrated);
            prefs.edit().putBoolean(KEY_VOL_MIGRATED, true).apply();
            removeLegacyOrderIds(removedIds);
            return migrated;
        }
        if (removed) saveLegacyButtons(cleaned);
        removeLegacyOrderIds(removedIds);
        return cleaned;
    }

    private void saveLegacyButtons(List<DeckButton> buttons) {
        prefs.edit().putString(KEY_BUTTONS, DeckButton.toListJson(buttons)).apply();
    }

    private List<String> loadLegacyOrder() {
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

    private void saveLegacyOrder(List<String> order) {
        JSONArray arr = new JSONArray();
        if (order != null) {
            for (String id : order) {
                if (id != null) arr.put(id);
            }
        }
        prefs.edit().putString(KEY_TILE_ORDER, arr.toString()).apply();
    }

    private void removeLegacyOrderIds(List<String> removedIds) {
        if (removedIds.isEmpty()) return;
        List<String> order = loadLegacyOrder();
        List<String> kept = new ArrayList<>();
        for (String id : order) {
            if (!removedIds.contains(id)) kept.add(id);
        }
        if (kept.size() != order.size()) saveLegacyOrder(kept);
    }

    public static boolean isRemovedButton(DeckButton b) {
        if (b == null) return false;
        String action = b.action != null ? b.action.trim() : "";
        String spec = b.specId != null ? b.specId.trim() : "";
        return "monitor_off".equalsIgnoreCase(action) || "monitor_off".equalsIgnoreCase(spec);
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
        ProfileState st = loadState();
        DeckProfile p = findById(st.profiles, st.active);
        if (p == null) return;
        p.buttons = new ArrayList<>();
        if (buttons != null) p.buttons.addAll(buttons);
        saveState(st);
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
        DeckProfile p = getActiveProfile();
        List<String> out = new ArrayList<>();
        if (p != null) out.addAll(p.order);
        return out;
    }

    public void saveOrder(List<String> order) {
        ProfileState st = loadState();
        DeckProfile p = findById(st.profiles, st.active);
        if (p == null) return;
        p.order = new ArrayList<>();
        if (order != null) {
            for (String id : order) {
                if (id != null && !id.isEmpty()) p.order.add(id);
            }
        }
        saveState(st);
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
