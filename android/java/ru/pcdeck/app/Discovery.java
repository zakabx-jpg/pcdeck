package ru.pcdeck.app;

import android.content.Context;
import android.net.wifi.WifiManager;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;

import org.json.JSONObject;

import java.net.DatagramPacket;
import java.net.DatagramSocket;
import java.net.InetAddress;
import java.net.InterfaceAddress;
import java.net.NetworkInterface;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.Enumeration;
import java.util.HashSet;
import java.util.List;
import java.util.Set;

public final class Discovery {
    private Discovery() {}

    public static final int DISCOVERY_PORT = 47777;
    private static final String MAGIC = "PCDECK_DISCOVER_V1";

    public static class Pc {
        public final String name;
        public final String host;
        public final int port;

        Pc(String name, String host, int port) {
            this.name = name;
            this.host = host;
            this.port = port;
        }
    }

    public interface Callback {
        void onFinished(List<Pc> results);
    }

    public static void discover(Context ctx, final Callback cb) {
        final Context app = ctx.getApplicationContext();
        final Handler main = new Handler(Looper.getMainLooper());
        Thread t = new Thread(new Runnable() {
            @Override
            public void run() {
                final List<Pc> found = collect(app);
                main.post(new Runnable() {
                    @Override
                    public void run() {
                        cb.onFinished(found);
                    }
                });
            }
        }, "pcdeck-discovery");
        t.setDaemon(true);
        t.start();
    }

    private static List<Pc> collect(Context app) {
        List<Pc> found = new ArrayList<>();
        WifiManager.MulticastLock lock = null;
        DatagramSocket sock = null;
        try {
            try {
                WifiManager wm = (WifiManager) app.getSystemService(Context.WIFI_SERVICE);
                if (wm != null) {
                    lock = wm.createMulticastLock("pcdeck_discovery");
                    lock.setReferenceCounted(false);
                    lock.acquire();
                }
            } catch (Exception ignored) {
            }
            sock = new DatagramSocket();
            sock.setBroadcast(true);
            sock.setSoTimeout(220);
            byte[] payload = MAGIC.getBytes(StandardCharsets.UTF_8);
            Set<String> targets = new HashSet<>();
            targets.add("255.255.255.255");
            try {
                Enumeration<NetworkInterface> ifs = NetworkInterface.getNetworkInterfaces();
                while (ifs != null && ifs.hasMoreElements()) {
                    NetworkInterface nif = ifs.nextElement();
                    try {
                        if (!nif.isUp() || nif.isLoopback()) continue;
                        for (InterfaceAddress ia : nif.getInterfaceAddresses()) {
                            InetAddress b = ia.getBroadcast();
                            if (b != null) targets.add(b.getHostAddress());
                        }
                    } catch (Exception ignored) {
                    }
                }
            } catch (Exception ignored) {
            }
            long deadline = SystemClock.elapsedRealtime() + 2200;
            long lastSend = 0;
            int rounds = 0;
            Set<String> seen = new HashSet<>();
            byte[] buf = new byte[2048];
            while (true) {
                long now = SystemClock.elapsedRealtime();
                if (now >= deadline || found.size() >= 6) break;
                if (now - lastSend > 430 && rounds < 4) {
                    for (String ip : targets) {
                        try {
                            DatagramPacket out = new DatagramPacket(payload, payload.length, InetAddress.getByName(ip), DISCOVERY_PORT);
                            sock.send(out);
                        } catch (Exception ignored) {
                        }
                    }
                    lastSend = now;
                    rounds++;
                }
                try {
                    DatagramPacket in = new DatagramPacket(buf, buf.length);
                    sock.receive(in);
                    String txt = new String(in.getData(), in.getOffset(), in.getLength(), StandardCharsets.UTF_8).trim();
                    JSONObject o = new JSONObject(txt);
                    if (!"PCDECK_SERVER".equals(o.optString("magic", ""))) continue;
                    String host = in.getAddress().getHostAddress();
                    int port = o.optInt("port", 8765);
                    String name = o.optString("name", host);
                    if (name.length() == 0) name = host;
                    String key = host + ":" + port;
                    if (seen.add(key)) {
                        found.add(new Pc(name, host, port));
                        long shorten = SystemClock.elapsedRealtime() + 400;
                        if (deadline > shorten) deadline = shorten;
                    }
                } catch (java.net.SocketTimeoutException ignored) {
                } catch (Exception ignored) {
                }
            }
        } catch (Exception ignored) {
        } finally {
            if (sock != null) {
                try {
                    sock.close();
                } catch (Exception ignored) {
                }
            }
            if (lock != null) {
                try {
                    lock.release();
                } catch (Exception ignored) {
                }
            }
        }
        return found;
    }
}
