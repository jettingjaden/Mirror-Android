package com.mirrorstudio.companion;

import android.accessibilityservice.AccessibilityService;
import android.accessibilityservice.GestureDescription;
import android.graphics.Path;
import android.view.accessibility.AccessibilityEvent;

public final class ControlService extends AccessibilityService {
    private static volatile ControlService current;
    public static boolean available() { return current != null; }
    public static boolean action(String action, float x, float y, float x2, float y2, int width, int height) {
        ControlService service = current;
        if (service == null) return false;
        if ("home".equals(action)) return service.performGlobalAction(GLOBAL_ACTION_HOME);
        if ("back".equals(action)) return service.performGlobalAction(GLOBAL_ACTION_BACK);
        if ("recents".equals(action)) return service.performGlobalAction(GLOBAL_ACTION_RECENTS);
        if (!"tap".equals(action) && !"swipe".equals(action)) return false;
        if (!valid(x) || !valid(y) || !valid(x2) || !valid(y2)) return false;
        Path path = new Path();
        path.moveTo(x * width, y * height);
        if ("swipe".equals(action)) path.lineTo(x2 * width, y2 * height);
        GestureDescription.StrokeDescription stroke = new GestureDescription.StrokeDescription(path, 0, "tap".equals(action) ? 60 : 350);
        return service.dispatchGesture(new GestureDescription.Builder().addStroke(stroke).build(), null, null);
    }
    private static boolean valid(float v) { return !Float.isNaN(v) && v >= 0 && v <= 1; }
    @Override public void onAccessibilityEvent(AccessibilityEvent event) { }
    @Override public void onInterrupt() { }
    @Override protected void onServiceConnected() { super.onServiceConnected(); current = this; }
    @Override public void onDestroy() { current = null; super.onDestroy(); }
}
