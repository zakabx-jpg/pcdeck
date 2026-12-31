package ru.pcdeck.app;

import org.json.JSONArray;
import org.json.JSONObject;

import java.util.ArrayList;
import java.util.List;
import java.util.UUID;

public class DeckProfile {
    public static final int MAX_NAME_LENGTH = 24;

    public String id;
    public String name;
    public List<DeckButton> buttons = new ArrayList<>();
    public List<String> order = new ArrayList<>();

    public DeckProfile() {
        this.id = UUID.randomUUID().toString();
        this.name = "Профиль";
    }

    public DeckProfile(String id, String name) {
        this.id = id;
        this.name = name;
    }

    public static String sanitizeName(String raw) {
        if (raw == null) return "";
        String name = raw.trim();
        if (name.length() > MAX_NAME_LENGTH) name = name.substring(0, MAX_NAME_LENGTH).trim();
        return name;
    }

    public JSONObject toJson() {
        JSONObject o = new JSONObject();
        try {
            o.put("id", id);
            o.put("name", name);
            JSONArray bArr = new JSONArray();
            for (DeckButton b : buttons) {
                if (b != null) bArr.put(b.toJson());
            }
            o.put("buttons", bArr);
            JSONArray oArr = new JSONArray();
            for (String tileId : order) {
                if (tileId != null && !tileId.isEmpty()) oArr.put(tileId);
            }
            o.put("order", oArr);
        } catch (Exception ignored) {
        }
        return o;
    }

    public static DeckProfile fromJson(JSONObject o) {
        DeckProfile p = new DeckProfile();
        p.id = o.optString("id", "");
        if (p.id.isEmpty()) p.id = UUID.randomUUID().toString();
        p.name = sanitizeName(o.optString("name", ""));
        if (p.name.isEmpty()) p.name = "Профиль";
        JSONArray bArr = o.optJSONArray("buttons");
        if (bArr != null) {
            for (int i = 0; i < bArr.length(); i++) {
                JSONObject bo = bArr.optJSONObject(i);
                if (bo != null) p.buttons.add(DeckButton.fromJson(bo));
            }
        }
        JSONArray oArr = o.optJSONArray("order");
        if (oArr != null) {
            for (int i = 0; i < oArr.length(); i++) {
                Object v = oArr.opt(i);
                if (v instanceof String && !((String) v).isEmpty()) p.order.add((String) v);
            }
        }
        return p;
    }

    public static DeckButton copyButton(DeckButton src) {
        if (src == null) return null;
        DeckButton copy = DeckButton.fromJson(src.toJson());
        try {
            copy.params = new JSONObject(src.params != null ? src.params.toString() : "{}");
        } catch (Exception ignored) {
            copy.params = new JSONObject();
        }
        return copy;
    }
}
