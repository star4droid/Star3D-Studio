package com.star3d.notices;

import android.app.*;
import android.content.*;
import android.content.pm.PackageManager;
import android.graphics.*;
import android.os.*;
import android.service.notification.StatusBarNotification;
import java.util.*;
import org.json.*;

/** Local notifications: shows them now or later, also when the game is closed, and puts waiting ones back after the phone restarts. */
public final class Notices extends BroadcastReceiver {
    static final String SHOW = "com.star3d.notices.SHOW", KEEP = "star3d.notices", ID = "star3d.id", DATA = "star3d.data";

    static SharedPreferences keep(Context c) { return c.getSharedPreferences(KEEP, 0); }
    static NotificationManager man(Context c) { return (NotificationManager) c.getSystemService(Context.NOTIFICATION_SERVICE); }

    public static void channel(Context c, String id, String name, String about, int importance, boolean badge, boolean lights, boolean vibrate, boolean dnd, int lock, String pattern) {
        NotificationChannel n = new NotificationChannel(id, name, importance);
        n.setDescription(about); n.setShowBadge(badge); n.enableLights(lights); n.enableVibration(vibrate); n.setBypassDnd(dnd); n.setLockscreenVisibility(lock);
        if (!pattern.isEmpty()) { String[] p = pattern.split(","); long[] v = new long[p.length]; for (int i = 0; i < v.length; i++) v[i] = Long.parseLong(p[i]); n.setVibrationPattern(v); }
        man(c).createNotificationChannel(n);
    }
    public static void dropChannel(Context c, String id) { man(c).deleteNotificationChannel(id); }
    public static String channels(Context c) throws JSONException {
        JSONArray a = new JSONArray();
        for (NotificationChannel n : man(c).getNotificationChannels()) a.put(new JSONObject().put("id", n.getId()).put("name", String.valueOf(n.getName())).put("about", n.getDescription() == null ? "" : n.getDescription()).put("importance", n.getImportance()));
        return a.toString();
    }

    /** what: id, channel, title, text, when (ms since 1970, 0 now), repeat (ms, 0 never), and the look. */
    public static void send(Context c, String what, boolean exact) throws JSONException {
        JSONObject o = new JSONObject(what); long when = o.optLong("when");
        if (when <= System.currentTimeMillis() + 50) { show(c, o); if (o.optLong("repeat") <= 0) { forget(c, o.getInt("id")); return; } o.put("when", next(o)); }
        o.put("exact", exact); keep(c).edit().putString("" + o.getInt("id"), o.toString()).apply(); alarm(c, o);
    }
    static long next(JSONObject o) { long w = o.optLong("when"), r = o.optLong("repeat"), now = System.currentTimeMillis(); if (w <= 0) w = now; return w > now ? w : w + ((now - w) / r + 1) * r; }
    static PendingIntent later(Context c, int id, int more) { return PendingIntent.getBroadcast(c, id, new Intent(c, Notices.class).setAction(SHOW).putExtra(ID, id), more | PendingIntent.FLAG_IMMUTABLE); }
    static void alarm(Context c, JSONObject o) {
        AlarmManager a = (AlarmManager) c.getSystemService(Context.ALARM_SERVICE); PendingIntent p = later(c, o.optInt("id"), PendingIntent.FLAG_UPDATE_CURRENT); long w = o.optLong("when");
        if (o.optBoolean("exact") && exactAllowed(c)) a.setExactAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, w, p); else a.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, w, p);
    }
    public static boolean exactAllowed(Context c) { return Build.VERSION.SDK_INT < 31 || ((AlarmManager) c.getSystemService(Context.ALARM_SERVICE)).canScheduleExactAlarms(); }
    static void forget(Context c, int id) { keep(c).edit().remove("" + id).apply(); }

    /** which: 1 waiting, 2 shown, 3 both. */
    public static void cancel(Context c, int id, int which) {
        if ((which & 1) != 0) { PendingIntent p = later(c, id, PendingIntent.FLAG_NO_CREATE); if (p != null) { ((AlarmManager) c.getSystemService(Context.ALARM_SERVICE)).cancel(p); p.cancel(); } forget(c, id); }
        if ((which & 2) != 0) man(c).cancel(id);
    }
    public static void cancelAll(Context c, int which) { if ((which & 1) != 0) for (String k : new ArrayList<>(keep(c).getAll().keySet())) cancel(c, Integer.parseInt(k), 1); if ((which & 2) != 0) man(c).cancelAll(); }
    /** 0 unknown, 1 waiting, 2 shown. */
    public static int status(Context c, int id) { if (keep(c).contains("" + id)) return 1; for (StatusBarNotification s : man(c).getActiveNotifications()) if (s.getId() == id) return 2; return 0; }
    public static boolean allowed(Context c) { return man(c).areNotificationsEnabled(); }
    public static void openSettings(Activity a, String channel) {
        Intent i = channel.isEmpty() ? new Intent("android.settings.APP_NOTIFICATION_SETTINGS") : new Intent("android.settings.CHANNEL_NOTIFICATION_SETTINGS").putExtra("android.provider.extra.CHANNEL_ID", channel);
        a.startActivity(i.putExtra("android.provider.extra.APP_PACKAGE", a.getPackageName()));
    }
    public static void askExact(Activity a) { if (Build.VERSION.SDK_INT >= 31 && !exactAllowed(a)) a.startActivity(new Intent("android.settings.REQUEST_SCHEDULE_EXACT_ALARM", android.net.Uri.parse("package:" + a.getPackageName()))); }
    /** The notification that opened the game, or nothing. */
    public static String opened(Activity a) { Intent i = a.getIntent(); String s = i == null ? null : i.getStringExtra(DATA); return s == null ? "" : s; }
    public static void seen(Activity a) { if (a.getIntent() != null) a.getIntent().removeExtra(DATA); }
    static final ArrayDeque<String> came = new ArrayDeque<>(); static boolean open;
    /** While the game is open the notifications that come are also told to it. */
    public static synchronized String take() { open = true; String s = came.poll(); return s == null ? "" : s; }

    static void show(Context c, JSONObject o) throws JSONException {
        String ch = o.optString("channel"); if (man(c).getNotificationChannel(ch) == null) man(c).createNotificationChannel(new NotificationChannel(ch, ch.isEmpty() ? "Game" : ch, NotificationManager.IMPORTANCE_DEFAULT));
        Notification.Builder b = new Notification.Builder(c, ch); PackageManager pm = c.getPackageManager(); int id = o.getInt("id");
        String small = o.optString("small"), large = o.optString("large"), big = o.optString("picture");
        Bitmap s = small.isEmpty() ? null : BitmapFactory.decodeFile(small), l = large.isEmpty() ? null : BitmapFactory.decodeFile(large), p = big.isEmpty() ? null : BitmapFactory.decodeFile(big);
        if (s != null) b.setSmallIcon(android.graphics.drawable.Icon.createWithBitmap(s)); else b.setSmallIcon(android.R.drawable.ic_popup_reminder);
        if (l != null) b.setLargeIcon(l);
        b.setContentTitle(o.optString("title")).setContentText(o.optString("text")).setAutoCancel(o.optBoolean("autoCancel", true)).setNumber(o.optInt("number")).setUsesChronometer(o.optBoolean("chronometer")).setGroupSummary(o.optBoolean("groupSummary")).setGroupAlertBehavior(o.optInt("groupAlert")).setOngoing(o.optBoolean("ongoing")).setOnlyAlertOnce(o.optBoolean("alertOnce")).setLocalOnly(o.optBoolean("localOnly"));
        if (o.has("color")) b.setColor(o.getInt("color")); if (!o.optString("group").isEmpty()) b.setGroup(o.getString("group")); if (!o.optString("sort").isEmpty()) b.setSortKey(o.getString("sort"));
        if (o.optBoolean("showTime")) { b.setShowWhen(true); long t = o.optLong("stamp"); if (t > 0) b.setWhen(t); } if (o.optLong("timeout") > 0) b.setTimeoutAfter(o.getLong("timeout"));
        if (p != null) b.setStyle(new Notification.BigPictureStyle().bigPicture(p)); else if (o.optInt("style") == 2) b.setStyle(new Notification.BigTextStyle().bigText(o.optString("text")));
        Intent run = pm.getLaunchIntentForPackage(c.getPackageName()); if (run != null) b.setContentIntent(PendingIntent.getActivity(c, id, run.addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP).putExtra(DATA, o.toString()), PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE));
        boolean here = front(); if (!here || o.optBoolean("inFront", true)) man(c).notify(id, b.build());
        synchronized (Notices.class) { if (open) { came.add(o.toString()); if (came.size() > 64) came.poll(); } }
    }
    static boolean front() { ActivityManager.RunningAppProcessInfo i = new ActivityManager.RunningAppProcessInfo(); ActivityManager.getMyMemoryState(i); return i.importance == ActivityManager.RunningAppProcessInfo.IMPORTANCE_FOREGROUND; }

    @Override public void onReceive(Context c, Intent i) {
        try {
            if (SHOW.equals(i.getAction())) {
                int id = i.getIntExtra(ID, 0); String s = keep(c).getString("" + id, null); if (s == null) return; JSONObject o = new JSONObject(s); show(c, o);
                if (o.optLong("repeat") > 0) { o.put("when", next(o)); keep(c).edit().putString("" + id, o.toString()).apply(); alarm(c, o); } else forget(c, id);
            } else for (Object v : keep(c).getAll().values()) { JSONObject o = new JSONObject((String) v); if (o.optLong("when") <= System.currentTimeMillis()) { show(c, o); if (o.optLong("repeat") <= 0) { forget(c, o.getInt("id")); continue; } o.put("when", next(o)); keep(c).edit().putString("" + o.getInt("id"), o.toString()).apply(); } alarm(c, o); }
        } catch (JSONException e) { android.util.Log.w("Star3D", "notification", e); }
    }
}
