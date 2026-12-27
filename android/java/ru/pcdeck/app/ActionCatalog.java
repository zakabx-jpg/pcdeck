package ru.pcdeck.app;

import org.json.JSONObject;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;

public final class ActionCatalog {
    private ActionCatalog() {}

    public static final int KIND_NONE = 0;
    public static final int KIND_RUN = 1;
    public static final int KIND_HOTKEY = 2;
    public static final int KIND_APP_HOTKEY = 3;

    public static class Spec {
        public final String id;
        public final String title;
        public final String action;
        public final JSONObject params;
        public final String defaultLabel;
        public final String defaultIcon;
        public final int defaultColor;
        public final int paramKind;
        public final String hint;

        Spec(String id, String title, String action, JSONObject params, String defaultLabel,
             String defaultIcon, int defaultColor, int paramKind, String hint) {
            this.id = id;
            this.title = title;
            this.action = action;
            this.params = params;
            this.defaultLabel = defaultLabel;
            this.defaultIcon = defaultIcon;
            this.defaultColor = defaultColor;
            this.paramKind = paramKind;
            this.hint = hint;
        }
    }

    public static final List<Spec> SPECS = buildSpecs();
    private static final List<String> KEY_NAMES = new ArrayList<>();
    private static final List<String> KEY_LABELS = new ArrayList<>();

    private static JSONObject p(String... kv) {
        JSONObject o = new JSONObject();
        try {
            for (int i = 0; i + 1 < kv.length; i += 2) o.put(kv[i], kv[i + 1]);
        } catch (Exception ignored) {
        }
        return o;
    }

    private static List<Spec> buildSpecs() {
        List<Spec> s = new ArrayList<>();
        s.add(new Spec("discord_mute", "Микрофон Discord (вкл/выкл)", "discord_mute", p(),
                "Микрофон", "🎙️", 0xFF5865F2, KIND_NONE,
                "Отправляет в Discord сочетание Ctrl+Shift+M. Если в Discord горячие клавиши изменены или отключены, создайте свою комбинацию."));
        s.add(new Spec("discord_deafen", "Звук Discord (вкл/выкл)", "discord_deafen", p(),
                "Звук Discord", "🎧", 0xFF6366F1, KIND_NONE,
                "Отправляет Ctrl+Shift+D — Discord переключает режим «Не слышу»."));
        s.add(new Spec("discord_focus", "Окно Discord", "discord_focus", p(),
                "Discord", "💬", 0xFF7C3AED, KIND_NONE,
                "Переключается на окно Discord. Если Discord не запущен — запускает его."));
        s.add(new Spec("window_minimize", "Свернуть активное окно", "window_minimize", p(),
                "Свернуть окно", "➖", 0xFF64748B, KIND_NONE,
                "Сворачивает окно, которое сейчас активно на компьютере."));
        s.add(new Spec("window_maximize", "Развернуть / восстановить окно", "window_maximize", p(),
                "Размер окна", "🔲", 0xFF06B6D4, KIND_NONE,
                "Разворачивает активное окно на весь экран или возвращает прежний размер."));
        s.add(new Spec("window_close", "Закрыть активное окно", "window_close", p(),
                "Закрыть окно", "❌", 0xFFEF4444, KIND_NONE,
                "Аккуратно закрывает активное окно — как нажатие на крестик."));
        s.add(new Spec("show_desktop", "Показать рабочий стол", "show_desktop", p(),
                "Рабочий стол", "🖥️", 0xFF3B82F6, KIND_NONE,
                "Сворачивает все окна и показывает рабочий стол. Повторное нажатие возвращает окна."));
        s.add(new Spec("task_switch", "Переключить окно (Alt+Tab)", "task_switch", p(),
                "Alt+Tab", "🔄", 0xFF8B5CF6, KIND_NONE,
                "Переключает фокус на следующее окно на компьютере."));
        s.add(new Spec("run", "Запустить программу или файл", "run", p(),
                "Программа", "🚀", 0xFF3B82F6, KIND_RUN,
                "Например: notepad.exe, C:\\Games\\game.exe или https://ya.ru. Поле «Окно для фокуса» помогает переключаться на уже открытое приложение."));
        s.add(new Spec("explorer", "Открыть проводник", "explorer", p(),
                "Проводник", "📁", 0xFFF97316, KIND_NONE,
                "Открывает Проводник Windows."));
        s.add(new Spec("media_play_pause", "Медиа: Play / Пауза", "media", p("command", "play_pause"),
                "Play / Пауза", "⏯️", 0xFF10B981, KIND_NONE,
                "Работает с активным медиаплеером или браузером."));
        s.add(new Spec("media_next", "Медиа: следующий трек", "media", p("command", "next"),
                "Следующий трек", "⏭️", 0xFF10B981, KIND_NONE,
                "Переключает на следующий трек."));
        s.add(new Spec("media_prev", "Медиа: предыдущий трек", "media", p("command", "prev"),
                "Предыдущий трек", "⏮️", 0xFF10B981, KIND_NONE,
                "Переключает на предыдущий трек."));
        s.add(new Spec("media_volume_up", "Громкость +", "media", p("command", "volume_up"),
                "Громче", "🔊", 0xFF14B8A6, KIND_NONE,
                "Увеличивает громкость системы на компьютере."));
        s.add(new Spec("media_volume_down", "Громкость −", "media", p("command", "volume_down"),
                "Тише", "🔉", 0xFF14B8A6, KIND_NONE,
                "Уменьшает громкость системы на компьютере."));
        s.add(new Spec("media_mute", "Выключить звук системы", "media", p("command", "mute"),
                "Без звука", "🔇", 0xFF64748B, KIND_NONE,
                "Включает и выключает звук системы."));
        s.add(new Spec("lock", "Заблокировать компьютер", "lock", p(),
                "Блокировка", "🔒", 0xFFF59E0B, KIND_NONE,
                "Блокирует сеанс Windows — как Win+L."));
        s.add(new Spec("monitor_off", "Выключить монитор", "monitor_off", p(),
                "Экран выкл", "🌙", 0xFF64748B, KIND_NONE,
                "Выключает дисплей до нажатия клавиши или движения мыши."));
        s.add(new Spec("screenshot", "Скриншот (Win+Shift+S)", "hotkey", p("mods", "win,shift", "key", "S"),
                "Скриншот", "📸", 0xFFEC4899, KIND_NONE,
                "Открывает «Ножницы» Windows для выделения области экрана."));
        s.add(new Spec("hotkey", "Своя комбинация клавиш", "hotkey", p(),
                "Комбинация", "⌨️", 0xFF64748B, KIND_HOTKEY,
                "Клавиши отправляются активному окну на компьютере. Например, Ctrl+Shift+M или Win+D."));
        s.add(new Spec("app_hotkey", "Клавиша для программы", "app_hotkey", p(),
                "Клавиша для программы", "🎯", 0xFF0EA5E9, KIND_APP_HOTKEY,
                "Сервер переключится на окно выбранной программы, отправит ей сочетание клавиш и вернёт фокус обратно. Например, Photoshop.exe + Ctrl+S."));
        return s;
    }

    static {
        for (char ch = 'A'; ch <= 'Z'; ch++) {
            KEY_NAMES.add(String.valueOf(ch));
            KEY_LABELS.add(String.valueOf(ch));
        }
        for (char ch = '0'; ch <= '9'; ch++) {
            KEY_NAMES.add(String.valueOf(ch));
            KEY_LABELS.add(String.valueOf(ch));
        }
        for (int i = 1; i <= 12; i++) {
            KEY_NAMES.add("F" + i);
            KEY_LABELS.add("F" + i);
        }
        String[][] rest = new String[][] {
                {"TAB", "Tab"}, {"ENTER", "Enter"}, {"ESC", "Esc"}, {"SPACE", "Пробел"},
                {"BACKSPACE", "Backspace"}, {"DELETE", "Delete"}, {"HOME", "Home"}, {"END", "End"},
                {"PGUP", "Page Up"}, {"PGDN", "Page Down"}, {"UP", "↑"}, {"DOWN", "↓"},
                {"LEFT", "←"}, {"RIGHT", "→"}, {"PRINTSCREEN", "Print Screen"}, {"PAUSE", "Pause"}
        };
        for (String[] pair : rest) {
            KEY_NAMES.add(pair[0]);
            KEY_LABELS.add(pair[1]);
        }
    }

    public static String[] keyLabels() {
        return KEY_LABELS.toArray(new String[0]);
    }

    public static int keyIndex(String name) {
        int i = KEY_NAMES.indexOf(name);
        return i < 0 ? 0 : i;
    }

    public static String keyNameAt(int index) {
        if (index < 0 || index >= KEY_NAMES.size()) return "A";
        return KEY_NAMES.get(index);
    }

    public static int keyLabelIndex(String label) {
        int i = KEY_LABELS.indexOf(label);
        return i < 0 ? 0 : i;
    }

    public static int indexOfSpec(String specId, String action, JSONObject params) {
        if (specId != null) {
            for (int i = 0; i < SPECS.size(); i++) {
                if (SPECS.get(i).id.equals(specId)) return i;
            }
        }
        String command = params != null ? params.optString("command", "") : "";
        if ("media".equals(action) && command.length() > 0) {
            for (int i = 0; i < SPECS.size(); i++) {
                Spec sp = SPECS.get(i);
                if ("media".equals(sp.action) && command.equals(sp.params.optString("command", ""))) return i;
            }
        }
        if ("hotkey".equals(action) && params != null) {
            String mods = params.optString("mods", "");
            String key = params.optString("key", "");
            for (int i = 0; i < SPECS.size(); i++) {
                Spec sp = SPECS.get(i);
                if ("hotkey".equals(sp.action) && !"hotkey".equals(sp.id)
                        && mods.equals(sp.params.optString("mods", "")) && key.equals(sp.params.optString("key", ""))) {
                    return i;
                }
            }
        }
        for (int i = 0; i < SPECS.size(); i++) {
            if (SPECS.get(i).id.equals(action)) return i;
        }
        return 0;
    }

    public static List<String> specTitles() {
        List<String> titles = new ArrayList<>();
        for (Spec s : SPECS) titles.add(s.title);
        return titles;
    }

    public static List<String> iconChoices() {
        return new ArrayList<>(Arrays.asList(
                "🎙️", "🎧", "💬", "🔇", "🔊", "🔉", "⏯️", "⏭️", "⏮️", "⏹️",
                "🖥️", "➖", "🔲", "❌", "🔄", "🔒", "🌙", "📁", "📝", "🧮",
                "🌐", "📸", "⌨️", "🚀", "⚡", "🎮", "🎵", "📋", "🔍", "⚙️",
                "💡", "🖱️", "⏻"));
    }
}
