package ru.pcdeck.app;

import android.content.Context;
import android.graphics.drawable.Drawable;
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
            lp.width = sheetWidth();
            lp.height = WindowManager.LayoutParams.WRAP_CONTENT;
            lp.gravity = Gravity.BOTTOM | Gravity.CENTER_HORIZONTAL;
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

        Context ctx = getContext();
        String icon;
        String heading;
        String text;
        String action;
        Drawable glyphBg;
        int glyphColor;
        int buttonKind;
        int buttonColor;
        if ("shutdown".equals(command)) {
            icon = "⏻";
            heading = "Выключить компьютер?";
            text = "ПК выключится сразу. Все открытые программы будут закрыты — сохраните несохранённые данные.";
            action = "ВЫКЛЮЧИТЬ";
            glyphBg = Ui.glyphBg(ctx, 0xFFFF6B6B);
            glyphColor = 0xFFFF6B6B;
            buttonKind = Ui.BTN_DANGER;
            buttonColor = ctx.getColor(R.color.on_danger);
        } else if ("restart".equals(command)) {
            icon = "🔄";
            heading = "Перезагрузить компьютер?";
            text = "ПК перезагрузится сразу. Все открытые программы будут закрыты — сохраните несохранённые данные.";
            action = "ПЕРЕЗАГРУЗИТЬ";
            glyphBg = Ui.glyphBg(ctx, Ui.AMBER);
            glyphColor = Ui.AMBER;
            buttonKind = Ui.BTN_AMBER;
            buttonColor = ctx.getColor(R.color.on_amber);
        } else if ("sleep".equals(command)) {
            icon = "🌙";
            heading = "Спящий режим?";
            text = "ПК перейдёт в спящий режим. Разбудить его можно кнопкой питания или клавиатурой.";
            action = "УСЫПИТЬ";
            glyphBg = Ui.glyphAzureBg(ctx);
            glyphColor = Ui.ACCENT;
            buttonKind = Ui.BTN_ACCENT;
            buttonColor = Ui.ON_ACCENT;
        } else {
            icon = "!";
            heading = "Управление питанием?";
            text = "На компьютере будет выполнена команда питания.";
            action = "ВЫПОЛНИТЬ";
            glyphBg = Ui.glyphBg(ctx, 0xFFFF6B6B);
            glyphColor = 0xFFFF6B6B;
            buttonKind = Ui.BTN_DANGER;
            buttonColor = ctx.getColor(R.color.on_danger);
        }

        title.setText(heading);
        desc.setText(text);
        note.setText("Команда выполнится на компьютере сразу после подтверждения.");
        glyph.setIcon(icon);
        glyph.setColor(glyphColor);
        glyph.setBackground(glyphBg);
        btnConfirm.setText(action);
        btnConfirm.setBackground(Ui.buttonBg(ctx, buttonKind));
        btnConfirm.setTextColor(buttonColor);
        btnCancel.setBackground(Ui.buttonBg(ctx, Ui.BTN_GHOST));
        btnClose.setBackground(Ui.smallIconButtonBg(ctx));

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
