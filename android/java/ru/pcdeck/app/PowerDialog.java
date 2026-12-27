package ru.pcdeck.app;

import android.content.Context;
import android.os.Bundle;
import android.view.Gravity;
import android.view.View;
import android.view.Window;
import android.view.WindowManager;
import android.widget.TextView;

public class PowerDialog extends SheetDialog {
    public interface Listener {
        void onConfirm();
    }

    private final String command;
    private final Listener listener;

    public PowerDialog(Context c, String command, Listener l) {
        super(c, 0.6f);
        this.command = command == null ? "" : command.trim().toLowerCase();
        this.listener = l;
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.dialog_power);
        Window win = getWindow();
        if (win != null) {
            WindowManager.LayoutParams lp = win.getAttributes();
            lp.width = WindowManager.LayoutParams.MATCH_PARENT;
            lp.height = WindowManager.LayoutParams.WRAP_CONTENT;
            lp.gravity = Gravity.BOTTOM;
            lp.dimAmount = 0.72f;
            win.setAttributes(lp);
        }

        TextView title = findViewById(R.id.powerTitle);
        TextView desc = findViewById(R.id.powerDesc);
        TextView note = findViewById(R.id.powerNote);
        PixelIconView glyph = findViewById(R.id.powerGlyph);
        TextView btnConfirm = findViewById(R.id.btnPowerConfirm);
        View btnCancel = findViewById(R.id.btnPowerCancel);
        View btnClose = findViewById(R.id.btnPowerClose);

        String icon;
        String heading;
        String text;
        String action;
        int glyphBg;
        int glyphColor;
        int buttonBg;
        int buttonColor;
        if ("shutdown".equals(command)) {
            icon = "⏻";
            heading = "Выключить компьютер?";
            text = "ПК выключится сразу. Все открытые программы будут закрыты — сохраните несохранённые данные.";
            action = "ВЫКЛЮЧИТЬ";
            glyphBg = R.drawable.bg_glyph_danger;
            glyphColor = 0xFFFF6B6B;
            buttonBg = R.drawable.bg_btn_danger;
            buttonColor = getContext().getColor(R.color.on_danger);
        } else if ("restart".equals(command)) {
            icon = "🔄";
            heading = "Перезагрузить компьютер?";
            text = "ПК перезагрузится сразу. Все открытые программы будут закрыты — сохраните несохранённые данные.";
            action = "ПЕРЕЗАГРУЗИТЬ";
            glyphBg = R.drawable.bg_glyph_amber;
            glyphColor = Ui.AMBER;
            buttonBg = R.drawable.bg_btn_amber;
            buttonColor = getContext().getColor(R.color.on_amber);
        } else if ("sleep".equals(command)) {
            icon = "🌙";
            heading = "Спящий режим?";
            text = "ПК перейдёт в спящий режим. Разбудить его можно кнопкой питания или клавиатурой.";
            action = "УСЫПИТЬ";
            glyphBg = R.drawable.bg_glyph_azure;
            glyphColor = Ui.ACCENT;
            buttonBg = R.drawable.bg_btn_accent;
            buttonColor = getContext().getColor(R.color.on_accent);
        } else {
            icon = "!";
            heading = "Управление питанием?";
            text = "На компьютере будет выполнена команда питания.";
            action = "ВЫПОЛНИТЬ";
            glyphBg = R.drawable.bg_glyph_danger;
            glyphColor = 0xFFFF6B6B;
            buttonBg = R.drawable.bg_btn_danger;
            buttonColor = getContext().getColor(R.color.on_danger);
        }

        title.setText(heading);
        desc.setText(text);
        note.setText("Команда выполнится на компьютере сразу после подтверждения.");
        glyph.setIcon(icon);
        glyph.setColor(glyphColor);
        glyph.setBackgroundResource(glyphBg);
        btnConfirm.setText(action);
        btnConfirm.setBackgroundResource(buttonBg);
        btnConfirm.setTextColor(buttonColor);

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
        btnConfirm.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                dismiss();
                if (listener != null) listener.onConfirm();
            }
        });
    }
}
