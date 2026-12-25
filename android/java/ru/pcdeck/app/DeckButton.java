package ru.pcdeck.app;

import org.json.JSONArray;
import org.json.JSONObject;

import java.util.ArrayList;
import java.util.List;
import java.util.UUID;

public class DeckButton {
    public String id;
    public String label;
    public String icon;
    public int color;
    public String specId;
    public String action;
    public JSONObject params;

    public DeckButton() {
        this.id = UUID.randomUUID().toString();
        this.label = "";
        this.icon = "⚡";
        this.color = 0xFF3B82F6;
        this.specId = "";
        this.action = "";
        this.params = new JSONObject();
    }

    public DeckButton(String label, String icon, int color, String specId, String action, JSONObject params) {
        this.id = UUID.randomUUID().toString();
        this.label = label;
        this.icon = icon;
        this.color = color;
        this.specId = specId;
        this.action = action;
        this.params = params != null ? params : new JSONObject();
    }

    public JSONObject toJson() {
        JSONObject o = new JSONObject();
        try {
            o.put("id", id);
            o.put("label", label);
            o.put("icon", icon);
            o.put("color", color);
            o.put("specId", specId);
            o.put("action", action);
            o.put("params", params != null ? params : new JSONObject());
        } catch (Exception ignored) {
        }
        return o;
    }

    public static DeckButton fromJson(JSONObject o) {
        DeckButton b = new DeckButton();
        b.id = o.optString("id", UUID.randomUUID().toString());
        b.label = o.optString("label", "");
        b.icon = o.optString("icon", "⚡");
        b.color = o.optInt("color", 0xFF3B82F6);
        b.specId = o.optString("specId", "");
        b.action = o.optString("action", "");
        JSONObject p = o.optJSONObject("params");
        b.params = p != null ? p : new JSONObject();
        return b;
    }

    public static String toListJson(List<DeckButton> list) {
        JSONArray arr = new JSONArray();
        for (DeckButton b : list) arr.put(b.toJson());
        return arr.toString();
    }

    public static List<DeckButton> fromListJson(String json) {
        try {
            JSONArray arr = new JSONArray(json);
            List<DeckButton> list = new ArrayList<>();
            for (int i = 0; i < arr.length(); i++) {
                JSONObject o = arr.optJSONObject(i);
                if (o != null) list.add(fromJson(o));
            }
            return list;
        } catch (Exception e) {
            return null;
        }
    }
}
